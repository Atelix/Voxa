import { describe, expect, it } from "vitest"
import { parseLook } from "./look"

describe("parseLook", () => {
	it("accepts the known looks", () => {
		expect(parseLook("glass")).toBe("glass")
		expect(parseLook("hybrid")).toBe("hybrid")
		expect(parseLook("solid")).toBe("solid")
	})

	it("ignores anything else", () => {
		expect(parseLook("liquid")).toBeUndefined()
		expect(parseLook(null)).toBeUndefined()
	})
})
