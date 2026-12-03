import { describe, expect, it } from "vitest"
import { AgendaItemState } from "@/logic/api"
import { isSlipPrinter, receiptPageCss, slipItems } from "./receipt"

describe("receiptPageCss", () => {
	it("makes the page as wide as the roll and as long as the slip, without margins", () => {
		// 378 px at 96 px per inch is 100 mm.
		expect(receiptPageCss("receipt80", 378)).toBe("@page { size: 80mm 101mm; margin: 0; }")
		expect(receiptPageCss("receipt58", 377.9)).toBe("@page { size: 58mm 100mm; margin: 0; }")
	})

	it("never asks for an empty page", () => {
		expect(receiptPageCss("receipt58", 0)).toBe("@page { size: 58mm 1mm; margin: 0; }")
	})
})

describe("slipItems", () => {
	it("keeps the items still to vote on, in agenda order", () => {
		const items = [
			{ position: 3, title: "Budget", state: AgendaItemState.Pending },
			{ position: 1, title: "Minutes", state: AgendaItemState.Closed },
			{ position: 2, title: "Board", state: AgendaItemState.Open },
		]
		expect(slipItems(items).map((i) => i.title)).toEqual(["Board", "Budget"])
	})
})

describe("isSlipPrinter", () => {
	it("accepts only the known printers", () => {
		expect(isSlipPrinter("receipt80")).toBe(true)
		expect(isSlipPrinter("a4")).toBe(true)
		expect(isSlipPrinter("receipt50")).toBe(false)
		expect(isSlipPrinter(null)).toBe(false)
	})
})
