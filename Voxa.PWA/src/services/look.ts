/**
 * PROTOTYPE: picks the experimental glass look (styles/glass.css). ?look=glass or ?look=hybrid switches it on and
 * remembers it in this browser; ?look=solid switches it off again.
 */
export type Look = "solid" | "hybrid" | "glass"

const KEY = "voxa-look"

export function parseLook(value: string | null | undefined): Look | undefined {
	return value === "solid" || value === "hybrid" || value === "glass" ? value : undefined
}

export function applyLook(): void {
	let look = parseLook(new URLSearchParams(window.location.search).get("look"))
	try {
		if (look) localStorage.setItem(KEY, look)
		else look = parseLook(localStorage.getItem(KEY))
	} catch {
		// Storage can be blocked; the parameter still applies to this page.
	}
	if (look && look !== "solid") document.documentElement.dataset.look = look
	else delete document.documentElement.dataset.look
}
