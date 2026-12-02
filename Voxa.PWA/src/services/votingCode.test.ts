import { describe, expect, it } from "vitest"
import { codesFromHash, formatCode, isCompleteCode, maskCode, votingLink } from "@/services/votingCode"

describe("voting codes", () => {
	it("formats what people type", () => {
		expect(formatCode("k7q2 m9xd a2b3")).toBe("K7Q2-M9XD-A2B3")
		expect(formatCode("K7Q")).toBe("K7Q")
		expect(formatCode("K7Q2M")).toBe("K7Q2-M")
		expect(formatCode("K7Q2-M9XD-A2B3-EXTRA")).toBe("K7Q2-M9XD-A2B3")
	})

	it("drops characters that are never in a code", () => {
		expect(formatCode("O0I1K7Q2M9XDA2B3")).toBe("K7Q2-M9XD-A2B3")
	})

	it("knows a complete code", () => {
		expect(isCompleteCode("K7Q2M9XDA2B3")).toBe(true)
		expect(isCompleteCode("K7Q2M9XDA2B")).toBe(false)
		expect(isCompleteCode("K7Q2M9XD")).toBe(false)
	})

	it("masks all but the last group", () => {
		expect(maskCode("K7Q2-M9XD-A2B3")).toBe("••••-••••-A2B3")
	})

	it("reads the code from a mail link", () => {
		expect(codesFromHash("#code=K7Q2M9XDA2B3")).toEqual(["K7Q2-M9XD-A2B3"])
		expect(codesFromHash("#code=K7Q2M9XD")).toEqual([])
		expect(codesFromHash("#other")).toEqual([])
	})

	it("reads every code from a link for several members", () => {
		expect(codesFromHash("#code=K7Q2M9XDA2B3,ABCD2345EFGH,K7Q2M9XDA2B3,XYZ")).toEqual([
			"K7Q2-M9XD-A2B3",
			"ABCD-2345-EFGH",
		])
	})
})

describe("votingLink", () => {
	it("puts every code in the link without dashes, so one scan signs in with all of them", () => {
		const link = votingLink("https://alv.example.org", ["K7Q2-M9XD-A2B3", "ABCD-2345-EFGH"])
		expect(link).toBe("https://alv.example.org/#code=K7Q2M9XDA2B3,ABCD2345EFGH")
		expect(codesFromHash(new URL(link).hash)).toEqual(["K7Q2-M9XD-A2B3", "ABCD-2345-EFGH"])
	})
})
