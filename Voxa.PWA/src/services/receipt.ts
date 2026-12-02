import { AgendaItemState } from "@/logic/api"

/** The paper a voting slip is printed on: an ordinary printer, or a till-receipt roll of 80 mm or 58 mm wide. */
export type SlipPrinter = "a4" | "receipt80" | "receipt58"

export const slipPrinters: readonly SlipPrinter[] = ["a4", "receipt80", "receipt58"]

export function isSlipPrinter(value: unknown): value is SlipPrinter {
	return typeof value === "string" && (slipPrinters as readonly string[]).includes(value)
}

/**
 * The roll width and the part of it a receipt printer can print on. An 80 mm printer prints 72 mm wide and a
 * 58 mm one 48 mm, which also fits the rolls sold as 50 mm.
 */
export const receiptSizes = {
	receipt80: { paper: 80, print: 72 },
	receipt58: { paper: 58, print: 48 },
} as const

export type ReceiptWidth = keyof typeof receiptSizes

/** The class on <body> while a receipt prints; the print styles then hide everything else. */
export const receiptPrintClass = "voxa-print-receipt"

const millimetresPerPixel = 25.4 / 96

/** One page exactly as long as the slip, without margins, so the printer cuts right under it. */
export function receiptPageCss(width: ReceiptWidth, heightPx: number): string {
	const height = Math.max(1, Math.ceil(heightPx * millimetresPerPixel))
	return `@page { size: ${receiptSizes[width].paper}mm ${height}mm; margin: 0; }`
}

/** A member's code on a slip. */
export type SlipCode = { name: string; code: string }

type SlipItem = { position: number; title: string; state: AgendaItemState }

/** The items a member signing in can still vote on, in agenda order; closed items are left off the slip. */
export function slipItems<T extends SlipItem>(items: readonly T[]): T[] {
	return items.filter((i) => i.state !== AgendaItemState.Closed).sort((a, b) => a.position - b.position)
}

/** Print the slip in `element` on its own, sized for the roll, and put the page back afterwards. */
export function printReceipt(element: HTMLElement, width: ReceiptWidth): void {
	const style = document.createElement("style")
	style.textContent = receiptPageCss(width, element.getBoundingClientRect().height)
	document.head.append(style)
	document.body.classList.add(receiptPrintClass)
	const restore = (): void => {
		window.removeEventListener("afterprint", restore)
		style.remove()
		document.body.classList.remove(receiptPrintClass)
	}
	window.addEventListener("afterprint", restore)
	window.print()
}
