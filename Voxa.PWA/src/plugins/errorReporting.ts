import type { App, ComponentPublicInstance } from "vue"
import type { Router } from "vue-router"
import { useApi } from "@/services/useApi"
import { APP_VERSION } from "@/services/appVersion"
import { createErrorReporter, type ErrorSource } from "@/services/errorReport"

/**
 * Sends uncaught errors (Vue component errors, uncaught exceptions and unhandled promise rejections) to the API, which
 * logs them next to its own errors, so they reach the same error webhook. Reporting is best effort and never raises
 * another error.
 */
export function installErrorReporting(app: App, router: Router): void {
	const toReport = createErrorReporter(APP_VERSION)
	const report = (error: unknown, source: ErrorSource, component?: string): void => {
		const body = toReport(error, source, router.currentRoute.value, component, navigator.onLine)
		if (!body) return
		useApi()
			.clientErrors.clientErrorsCreate(body)
			.catch(() => {
				// A failed report must not raise another error.
			})
	}

	const previousHandler = app.config.errorHandler
	app.config.errorHandler = (error, instance, info): void => {
		// With an error handler set, Vue no longer logs the error itself.
		console.error(error)
		report(error, "vue", describeComponent(instance, info))
		previousHandler?.(error, instance, info)
	}
	window.addEventListener("error", (event) => {
		// ResizeObserver's loop notice is harmless and fires on many pages.
		if (typeof event.message === "string" && event.message.startsWith("ResizeObserver loop")) return
		report(event.error ?? event.message, "window")
	})
	window.addEventListener("unhandledrejection", (event) => report(event.reason, "promise"))
}

function describeComponent(instance: ComponentPublicInstance | null, info: string): string {
	const options = instance?.$options as { name?: string; __name?: string } | undefined
	const name = options?.name ?? options?.__name ?? "unknown component"
	return `${name} (${info})`
}
