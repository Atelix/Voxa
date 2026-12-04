import type { ClientErrorReportRequest } from "@/logic/api"
import { ApiError } from "@/logic/ApiError"

export type ErrorSource = "vue" | "window" | "promise"

/** The route as the router knows it: its records, the last of which is the page that is open. */
export interface ReportedRoute {
	matched: readonly { path: string }[]
	name?: string | symbol | null
}

// Field limits of the API's ClientErrorReportRequest; longer reports are refused.
const MESSAGE_MAX_LENGTH = 1000
const STACK_MAX_LENGTH = 8000
const COMPONENT_MAX_LENGTH = 200
const ROUTE_MAX_LENGTH = 500
/** A page that keeps failing reports its first errors only; the API limits reports per client on top of this. */
export const MAX_REPORTS_PER_PAGE = 10

/**
 * Leaves out errors that say nothing about a bug in the app: failed API calls (the API logs its own errors, and
 * offline, timeouts and wrong codes are not bugs), requests the browser aborted or could not send, and cross-origin
 * "Script error." messages without details.
 */
export function shouldReport(error: unknown, online = true): boolean {
	if (!online) return false
	if (error === undefined || error === null) return false
	if (error instanceof ApiError) return false
	if (typeof Response !== "undefined" && error instanceof Response) return false
	if (error instanceof Error && (error.name === "AbortError" || error.name === "TimeoutError")) return false
	if (error instanceof TypeError && /failed to fetch|networkerror|load failed/i.test(error.message)) return false
	if (error === "Script error." || (error instanceof Error && error.message === "Script error.")) return false
	return true
}

/**
 * The route's pattern (such as "/hall/:meetingId") rather than its address, so ids and codes in the URL never end up
 * in error reports. Parameter patterns such as the GUID check are left out.
 */
export function reportedRoute(route: ReportedRoute): string {
	const path = route.matched.at(-1)?.path
	if (path) return path.replace(/\([^)]*\)/g, "")
	return typeof route.name === "string" ? route.name : "unknown route"
}

export function describeError(error: unknown): { message: string; stack?: string } {
	if (error instanceof Error) return { message: `${error.name}: ${error.message}`, stack: error.stack }
	if (typeof error === "string") return { message: error }
	try {
		return { message: JSON.stringify(error) ?? String(error) }
	} catch {
		return { message: String(error) }
	}
}

/**
 * Turns uncaught errors into reports for the API: each distinct error once per page load, and at most
 * MAX_REPORTS_PER_PAGE. Returns null for an error that is not reported.
 */
export function createErrorReporter(appVersion: string) {
	const reported = new Set<string>()
	return (
		error: unknown,
		source: ErrorSource,
		route: ReportedRoute,
		component?: string,
		online = true
	): ClientErrorReportRequest | null => {
		if (!shouldReport(error, online)) return null
		const { message, stack } = describeError(error)
		const key = `${source}|${message}|${firstStackFrame(stack)}`
		if (reported.has(key) || reported.size >= MAX_REPORTS_PER_PAGE) return null
		reported.add(key)
		return {
			message: truncate(message, MESSAGE_MAX_LENGTH) || "Unknown error",
			stack: stack ? truncate(stack, STACK_MAX_LENGTH) : null,
			source,
			component: component ? truncate(component, COMPONENT_MAX_LENGTH) : null,
			route: truncate(reportedRoute(route), ROUTE_MAX_LENGTH),
			appVersion,
		}
	}
}

function firstStackFrame(stack: string | undefined): string {
	return stack?.split("\n").find((line) => line.trim().startsWith("at ") || line.includes("@")) ?? ""
}

function truncate(value: string, maxLength: number): string {
	return value.length > maxLength ? value.slice(0, maxLength) : value
}
