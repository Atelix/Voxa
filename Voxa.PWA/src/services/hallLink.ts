/** The address of one agenda item's hall screen, for its slide in the meeting's presentation. */
export function hallItemUrl(meetingId: string, itemId: string, origin = window.location.origin): string {
	return `${origin}/hall/${meetingId}/item/${itemId}`
}

/** Copies text to the clipboard; false when the browser does not allow it, so the caller can show the text instead. */
export async function copyText(text: string): Promise<boolean> {
	try {
		await navigator.clipboard.writeText(text)
		return true
	} catch {
		return false
	}
}
