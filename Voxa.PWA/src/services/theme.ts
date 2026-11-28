/** Helpers to derive readable colours from a club's brand colours. */

const WHITE = "#FFFFFF"
const BLACK = "#000000"

/** The dark theme's surface (plugins/vuetify.ts); dark colours are checked against it. */
export const DARK_SURFACE = "#1C1F26"

function channels(hex: string): [number, number, number] {
	const value = hex.replace("#", "")
	return [0, 2, 4].map((i) => parseInt(value.slice(i, i + 2), 16)) as [number, number, number]
}

function toHex(values: number[]): string {
	return `#${values.map((c) => Math.round(c).toString(16).padStart(2, "0")).join("")}`.toUpperCase()
}

/** WCAG relative luminance, 0 (black) to 1 (white). */
export function luminance(hex: string): number {
	const [r, g, b] = channels(hex).map((c) => {
		const s = c / 255
		return s <= 0.03928 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4
	}) as [number, number, number]
	return 0.2126 * r + 0.7152 * g + 0.0722 * b
}

export function contrast(a: string, b: string): number {
	const [light, dark] = [luminance(a), luminance(b)].sort((x, y) => y - x) as [number, number]
	return (light + 0.05) / (dark + 0.05)
}

/** Black or white, whichever reads better on the colour. */
export function onColor(hex: string): string {
	return contrast(hex, WHITE) >= contrast(hex, BLACK) ? WHITE : BLACK
}

/** Mixes `amount` (0 to 1) of `other` into `hex`. */
export function mix(hex: string, other: string, amount: number): string {
	const a = channels(hex)
	const b = channels(other)
	return toHex(a.map((c, i) => c + (b[i] - c) * amount))
}

/** A very light tint of a colour, for selected cards and backgrounds. */
export function tint(hex: string, amount = 0.88): string {
	return mix(hex, WHITE, amount)
}

/**
 * The colour moved towards black (on a light background) or white (on a dark one) in small steps until it
 * reaches the contrast ratio against `background`. A colour that already reads well is returned unchanged.
 */
export function readableOn(hex: string, background: string, ratio = 4.5): string {
	const target = luminance(background) > 0.5 ? BLACK : WHITE
	for (let step = 0; step <= 20; step++) {
		const candidate = mix(hex, target, step / 20)
		if (contrast(candidate, background) >= ratio) return candidate
	}
	return target
}

/** The theme colours Voxa derives from a club's two brand colours, for one theme. */
export type BrandColors = Record<
	| "primary"
	| "on-primary"
	| "primary-container"
	| "on-primary-container"
	| "secondary"
	| "on-secondary"
	| "accent"
	| "on-accent"
	| "background",
	string
>

/**
 * The full set of brand colours for the light and dark theme. The primary colour carries the main action and
 * the selected state; the secondary colour is an accent (live markers, progress) and never fills a button.
 * Pale club colours are darkened (light theme) or lightened (dark theme) until text on them stays readable.
 */
export function brandColors(primary: string, secondary: string): { light: BrandColors; dark: BrandColors } {
	// A button in the primary colour needs 3:1 against the page to be seen as a control.
	const lightPrimary = readableOn(primary, WHITE, 3)
	const lightContainer = tint(lightPrimary, 0.88)
	const darkPrimary = readableOn(
		contrast(secondary, DARK_SURFACE) >= 3 ? secondary : tint(primary, 0.5),
		DARK_SURFACE,
		3
	)
	const darkContainer = mix(DARK_SURFACE, lightPrimary, 0.35)
	return {
		light: {
			primary: lightPrimary,
			"on-primary": onColor(lightPrimary),
			"primary-container": lightContainer,
			"on-primary-container": readableOn(lightPrimary, lightContainer),
			secondary,
			"on-secondary": onColor(secondary),
			accent: secondary,
			"on-accent": onColor(secondary),
			background: tint(lightPrimary, 0.96),
		},
		dark: {
			primary: darkPrimary,
			"on-primary": onColor(darkPrimary),
			"primary-container": darkContainer,
			"on-primary-container": readableOn(tint(lightPrimary, 0.8), darkContainer),
			secondary,
			"on-secondary": onColor(secondary),
			accent: secondary,
			"on-accent": onColor(secondary),
			background: mix("#111318", lightPrimary, 0.06),
		},
	}
}
