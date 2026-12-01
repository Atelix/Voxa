import { describe, expect, it } from "vitest"
import { chosenRoute, meetingProgress, prepSteps, type PrepFacts } from "@/services/meetingSteps"

const empty: PrepFacts = { itemCount: 0, voterCount: 0, pendingMail: 0, codesSent: 0, route: null }

function states(facts: PrepFacts): string[] {
	return prepSteps(facts).map((step) => `${step.key}:${step.state}`)
}

describe("meeting preparation steps", () => {
	it("marks the first unfinished step as next and the rest as not yet", () => {
		expect(states(empty)).toEqual(["meeting:done", "items:next", "members:todo", "codes:todo"])
	})

	it("moves on once there are agenda items and voters", () => {
		expect(states({ ...empty, itemCount: 4, voterCount: 8, pendingMail: 7 })).toEqual([
			"meeting:done",
			"items:done",
			"members:done",
			"codes:next",
		])
	})

	it("counts the codes step done only when every mailable code went out", () => {
		const facts = { ...empty, itemCount: 4, voterCount: 8, route: "mail" as const }
		expect(states({ ...facts, pendingMail: 7 }).at(-1)).toBe("codes:next")
		expect(states({ ...facts, pendingMail: 2, codesSent: 5 }).at(-1)).toBe("codes:next")
		expect(states({ ...facts, pendingMail: 0, codesSent: 7 }).at(-1)).toBe("codes:done")
	})

	it("counts the codes step done once the board chose the door, where codes are handed out on the day", () => {
		expect(states({ ...empty, itemCount: 4, voterCount: 8, pendingMail: 7, route: "door" }).at(-1)).toBe("codes:done")
	})

	it("keeps a later step done when an earlier one is not, so the board can work in any order", () => {
		expect(states({ ...empty, voterCount: 8, route: "door" })).toEqual([
			"meeting:done",
			"items:next",
			"members:done",
			"codes:done",
		])
	})
})

describe("the chosen way to hand out codes", () => {
	it("keeps the board's choice", () => {
		expect(chosenRoute("door", { codesSent: 5, checkedIn: 0 })).toBe("door")
		expect(chosenRoute("mail", { codesSent: 0, checkedIn: 0 })).toBe("mail")
	})

	it("follows what happened when nothing was chosen on this device", () => {
		expect(chosenRoute(null, { codesSent: 7, checkedIn: 2 })).toBe("mail")
		expect(chosenRoute(null, { codesSent: 3, checkedIn: 3 })).toBe("door")
		expect(chosenRoute(null, { codesSent: 0, checkedIn: 0 })).toBeNull()
		expect(chosenRoute("something else", { codesSent: 0, checkedIn: 0 })).toBeNull()
	})
})

describe("a meeting's progress in the list", () => {
	it("counts the steps done and names the next one", () => {
		expect(meetingProgress({ itemCount: 0, voterCount: 0, codesIssued: 0 })).toEqual({
			done: 1,
			total: 4,
			next: "items",
		})
		expect(meetingProgress({ itemCount: 3, voterCount: 0, codesIssued: 0 })).toEqual({
			done: 2,
			total: 4,
			next: "members",
		})
		expect(meetingProgress({ itemCount: 3, voterCount: 8, codesIssued: 0 })).toEqual({
			done: 3,
			total: 4,
			next: "codes",
		})
		expect(meetingProgress({ itemCount: 3, voterCount: 8, codesIssued: 8 })).toEqual({ done: 4, total: 4, next: null })
	})
})
