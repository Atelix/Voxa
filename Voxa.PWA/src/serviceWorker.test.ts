import { describe, expect, it } from "vitest"
import serviceWorkerSource from "../public/service-worker.js?raw"

describe("service worker", () => {
	// The image serves it with a policy that only allows the app's own scripts (docker/default.conf.template).
	it("imports no scripts from other hosts", () => {
		expect(serviceWorkerSource).not.toMatch(/importScripts\s*\(\s*["'`]https?:/)
	})
})
