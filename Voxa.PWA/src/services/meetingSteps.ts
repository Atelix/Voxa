import type { MeetingModel } from "@/logic/api"

/** The steps that prepare a meeting, in the order the board usually takes them. */
export type PrepStepKey = "meeting" | "items" | "members" | "codes"

/** Done, the first step still to do, or a later one still to do. */
export type StepState = "done" | "next" | "todo"

/** How members get their code: by email before the meeting, or when they sign in at the door. */
export type CodeRoute = "mail" | "door"

export interface PrepFacts {
	itemCount: number
	voterCount: number
	/** Voters with an email address who have no code yet. */
	pendingMail: number
	codesSent: number
	route: CodeRoute | null
}

export interface PrepStep {
	key: PrepStepKey
	state: StepState
}

function stepsFrom(done: Record<PrepStepKey, boolean>): PrepStep[] {
	const keys: PrepStepKey[] = ["meeting", "items", "members", "codes"]
	const next = keys.find((key) => !done[key])
	return keys.map((key) => ({ key, state: done[key] ? "done" : key === next ? "next" : "todo" }))
}

/**
 * Which preparation steps are done. The meeting itself exists, so its step is always done; the codes are done when
 * every member with an email address has one, or when the board hands them out at the door on the day.
 */
export function prepSteps(facts: PrepFacts): PrepStep[] {
	const codesDone = facts.route === "door" || (facts.route === "mail" && facts.codesSent > 0 && facts.pendingMail === 0)
	return stepsFrom({ meeting: true, items: facts.itemCount > 0, members: facts.voterCount > 0, codes: codesDone })
}

/**
 * The way to hand out codes: the board's choice on this device, else what already happened (codes sent beyond the
 * members signed in at the door means they were mailed), else not chosen yet.
 */
export function chosenRoute(stored: string | null, facts: { codesSent: number; checkedIn: number }): CodeRoute | null {
	if (stored === "mail" || stored === "door") return stored
	if (facts.codesSent > facts.checkedIn) return "mail"
	if (facts.checkedIn > 0) return "door"
	return null
}

/** A meeting's progress for the meetings list, where only the counts are known. */
export function meetingProgress(meeting: Pick<MeetingModel, "itemCount" | "voterCount" | "codesIssued">): {
	done: number
	total: number
	next: PrepStepKey | null
} {
	const steps = stepsFrom({
		meeting: true,
		items: meeting.itemCount > 0,
		members: meeting.voterCount > 0,
		codes: meeting.codesIssued > 0,
	})
	return {
		done: steps.filter((s) => s.state === "done").length,
		total: steps.length,
		next: steps.find((s) => s.state === "next")?.key ?? null,
	}
}

const routeKey = (meetingId: string): string => `voxa.codeRoute.${meetingId}`

/** The board's choice of route, remembered on this device; storage can be unavailable (private mode). */
export function loadRoute(meetingId: string): string | null {
	try {
		return localStorage.getItem(routeKey(meetingId))
	} catch {
		return null
	}
}

export function saveRoute(meetingId: string, route: CodeRoute): void {
	try {
		localStorage.setItem(routeKey(meetingId), route)
	} catch {
		// Not remembered; the choice still holds while the page is open.
	}
}
