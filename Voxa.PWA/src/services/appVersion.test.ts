import { describe, expect, it } from "vitest"
import { releaseUrl, versionsDiffer } from "./appVersion"

describe("versionsDiffer", () => {
	it("warns only when two real releases differ", () => {
		expect(versionsDiffer("1.2.0", "1.3.0")).toBe(true)
		expect(versionsDiffer("1.2.0", "1.2.0")).toBe(false)
		expect(versionsDiffer("1.2.0", null)).toBe(false)
		expect(versionsDiffer("development", "1.3.0")).toBe(false)
		expect(versionsDiffer("1.2.0", "development")).toBe(false)
	})
})

describe("releaseUrl", () => {
	it("links published releases to their GitHub release page", () => {
		expect(releaseUrl("1.0.0-beta.01")).toBe("https://github.com/Atelix/voxa/releases/tag/v1.0.0-beta.01")
		expect(releaseUrl("1.4.2")).toBe("https://github.com/Atelix/voxa/releases/tag/v1.4.2")
	})

	it("does not link development and staging builds", () => {
		expect(releaseUrl("development")).toBeNull()
		expect(releaseUrl("beta-1a2b3c4")).toBeNull()
	})
})
