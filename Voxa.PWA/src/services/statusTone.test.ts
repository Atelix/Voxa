import { describe, expect, it } from "vitest"
import { AgendaItemState, BallotItemStatus, MeetingStatus } from "@/logic/api"
import { ballotTone, itemTone, meetingTone } from "@/services/statusTone"

describe("status tones", () => {
	it("maps meeting statuses", () => {
		expect(meetingTone(MeetingStatus.Draft)).toBe("waiting")
		expect(meetingTone(MeetingStatus.Ready)).toBe("active")
		expect(meetingTone(MeetingStatus.Archived)).toBe("done")
	})

	it("marks an open item live and a pending item active while advance voting runs", () => {
		expect(itemTone(AgendaItemState.Open)).toBe("live")
		expect(itemTone(AgendaItemState.Closed)).toBe("done")
		expect(itemTone(AgendaItemState.Pending)).toBe("waiting")
		expect(itemTone(AgendaItemState.Pending, true)).toBe("active")
	})

	it("maps a voter's item statuses", () => {
		expect(ballotTone(BallotItemStatus.Open)).toBe("live")
		expect(ballotTone(BallotItemStatus.Voted)).toBe("done")
		expect(ballotTone(BallotItemStatus.Pending)).toBe("waiting")
		expect(ballotTone(BallotItemStatus.Closed)).toBe("waiting")
	})
})
