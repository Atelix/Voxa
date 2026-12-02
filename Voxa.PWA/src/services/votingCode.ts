/** The characters a code can contain: no 0, O, 1 or I, so they cannot be confused. */
export const CODE_ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"

/** Characters in a code (60 bits), shown in groups of four: XXXX-XXXX-XXXX. */
export const CODE_LENGTH = 12

/** A complete code with its dashes, the most the code fields accept. */
export const FORMATTED_CODE_LENGTH = CODE_LENGTH + CODE_LENGTH / 4 - 1

/** Uppercases, drops everything that cannot be in a code and adds the dashes: "k7q2 m9xd a2b3" becomes "K7Q2-M9XD-A2B3". */
export function formatCode(input: string): string {
	const clean = [...input.toUpperCase()]
		.filter((c) => CODE_ALPHABET.includes(c))
		.slice(0, CODE_LENGTH)
		.join("")
	return (clean.match(/.{1,4}/g) ?? []).join("-")
}

export function isCompleteCode(input: string): boolean {
	return formatCode(input).length === FORMATTED_CODE_LENGTH
}

/** "K7Q2-M9XD-A2B3" shown as "••••-••••-A2B3", so the code is not readable over someone's shoulder. */
export function maskCode(code: string): string {
	const formatted = formatCode(code)
	return formatted.length === FORMATTED_CODE_LENGTH ? `••••-••••-${formatted.slice(-4)}` : formatted
}

/**
 * The codes from a mail link: #code=K7Q2M9XDA2B3, or several separated by commas when one address serves several
 * members (#code=K7Q2M9XDA2B3,ABCD2345EFGH). The fragment never reaches a server, so the codes are not logged.
 */
export function codesFromHash(hash: string): string[] {
	const match = /code=([A-Za-z0-9,-]+)/.exec(hash)
	const codes = (match?.[1] ?? "").split(",").map(formatCode).filter(isCompleteCode)
	return [...new Set(codes)]
}

/** The voting page with the codes filled in, the link a code mail and a slip's QR code open (the reverse of codesFromHash). */
export function votingLink(origin: string, codes: readonly string[]): string {
	return `${origin}/#code=${codes.map((c) => c.replaceAll("-", "")).join(",")}`
}
