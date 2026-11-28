import { afterEach, describe, expect, it, vi } from "vitest"
import { copyText, hallItemUrl } from "./hallLink"

describe("hall item link", () => {
	afterEach(() => vi.unstubAllGlobals())

	it("points at the item's own hall screen", () => {
		expect(hallItemUrl("m-1", "i-2", "https://stem.example.org")).toBe("https://stem.example.org/hall/m-1/item/i-2")
	})

	it("reports whether the clipboard took the text", async () => {
		const writeText = vi.fn().mockResolvedValue(undefined)
		vi.stubGlobal("navigator", { clipboard: { writeText } })
		expect(await copyText("abc")).toBe(true)
		expect(writeText).toHaveBeenCalledWith("abc")

		vi.stubGlobal("navigator", { clipboard: { writeText: vi.fn().mockRejectedValue(new Error("denied")) } })
		expect(await copyText("abc")).toBe(false)

		vi.stubGlobal("navigator", {})
		expect(await copyText("abc")).toBe(false)
	})
})
