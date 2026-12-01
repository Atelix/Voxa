import { describe, expect, it } from "vitest"
import serviceWorkerSource from "../public/service-worker.js?raw"

describe("service worker", () => {
	// Earlier releases installed a service worker; this one only removes itself.
	it("unregisters itself and caches nothing", () => {
		expect(serviceWorkerSource).toContain("self.registration.unregister()")
		expect(serviceWorkerSource).not.toMatch(/caches\.|importScripts/)
	})
})
