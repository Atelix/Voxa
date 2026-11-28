import { describe, expect, it } from "vitest"
import { brandColors, contrast, DARK_SURFACE, mix, onColor, readableOn, tint } from "@/services/theme"

describe("brand colours", () => {
	it("puts white text on navy and black text on sky blue", () => {
		expect(onColor("#231E5B")).toBe("#FFFFFF")
		expect(onColor("#62CDF6")).toBe("#000000")
	})

	it("measures contrast like WCAG", () => {
		expect(contrast("#FFFFFF", "#000000")).toBeCloseTo(21, 0)
	})

	it("tints towards white", () => {
		expect(tint("#000000", 0.5)).toBe("#808080")
	})

	it("mixes two colours", () => {
		expect(mix("#000000", "#FFFFFF", 0)).toBe("#000000")
		expect(mix("#FF0000", "#0000FF", 0.5)).toBe("#800080")
	})

	it("keeps a readable colour and darkens a pale one", () => {
		expect(readableOn("#231E5B", "#FFFFFF")).toBe("#231E5B")
		const darkened = readableOn("#FFE45C", "#FFFFFF")
		expect(contrast(darkened, "#FFFFFF")).toBeGreaterThanOrEqual(4.5)
	})
})

describe("brandColors", () => {
	const clubs = [
		["#231E5B", "#62CDF6"],
		["#FFE45C", "#FFFFFF"],
		["#0E5A39", "#F2A93B"],
		["#000000", "#000000"],
	] as const

	it.each(clubs)("keeps text readable for %s and %s", (primary, secondary) => {
		const { light, dark } = brandColors(primary, secondary)
		expect(contrast(light.primary, "#FFFFFF")).toBeGreaterThanOrEqual(3)
		expect(contrast(light["on-primary"], light.primary)).toBeGreaterThanOrEqual(4.5)
		expect(contrast(light["on-primary-container"], light["primary-container"])).toBeGreaterThanOrEqual(4.5)
		expect(contrast(dark.primary, DARK_SURFACE)).toBeGreaterThanOrEqual(3)
		expect(contrast(dark["on-primary"], dark.primary)).toBeGreaterThanOrEqual(4.5)
		expect(contrast(dark["on-primary-container"], dark["primary-container"])).toBeGreaterThanOrEqual(4.5)
	})

	it("uses the club's colours unchanged when they read well", () => {
		const { light, dark } = brandColors("#231E5B", "#62CDF6")
		expect(light.primary).toBe("#231E5B")
		expect(light.accent).toBe("#62CDF6")
		expect(dark.primary).toBe("#62CDF6")
	})
})
