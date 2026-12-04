import { describe, expect, it } from "vitest"
import { ApiError } from "@/logic/ApiError"
import { MAX_REPORTS_PER_PAGE, createErrorReporter, reportedRoute, shouldReport } from "./errorReport"

const route = {
	matched: [{ path: "/" }, { path: "/item/:id([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})" }],
	name: "item",
}

describe("shouldReport", () => {
	it("reports errors in the app's own code", () => {
		expect(shouldReport(new TypeError("x is undefined"))).toBe(true)
		expect(shouldReport("Something broke")).toBe(true)
	})

	it("leaves out failed API calls, network failures and errors without details", () => {
		expect(shouldReport(new ApiError("server", 500))).toBe(false)
		expect(shouldReport(new TypeError("Failed to fetch"))).toBe(false)
		expect(shouldReport(new DOMException("Aborted", "AbortError"))).toBe(false)
		expect(shouldReport("Script error.")).toBe(false)
		expect(shouldReport(undefined)).toBe(false)
		expect(shouldReport(new TypeError("x is undefined"), false)).toBe(false)
	})
})

describe("reportedRoute", () => {
	it("gives the route pattern without ids or parameter checks", () => {
		expect(reportedRoute(route)).toBe("/item/:id")
		expect(reportedRoute({ matched: [], name: "start" })).toBe("start")
	})
})

describe("createErrorReporter", () => {
	it("builds a capped report from an error", () => {
		const report = createErrorReporter("1.4.0")(
			new TypeError("a".repeat(2000)),
			"vue",
			route,
			"ItemView (setup function)"
		)

		expect(report).toMatchObject({
			source: "vue",
			component: "ItemView (setup function)",
			route: "/item/:id",
			appVersion: "1.4.0",
		})
		expect(report?.message).toHaveLength(1000)
		expect(report?.stack).toContain("TypeError")
	})

	it("reports each distinct error once per page, and a limited number in all", () => {
		const toReport = createErrorReporter("1.4.0")
		const error = new Error("Same")

		expect(toReport(error, "window", route)).not.toBeNull()
		expect(toReport(error, "window", route)).toBeNull()
		for (let i = 1; i < MAX_REPORTS_PER_PAGE; i++) expect(toReport(`Error ${i}`, "promise", route)).not.toBeNull()
		expect(toReport("One more", "promise", route)).toBeNull()
	})
})
