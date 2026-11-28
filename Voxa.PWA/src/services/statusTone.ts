import { AgendaItemState, BallotItemStatus, MeetingStatus } from "@/logic/api"

/**
 * How a status looks, the same on every screen (StatusChip): waiting (not started), active (ready or running
 * before the meeting), live (open right now) and done (finished or voted).
 */
export type StatusTone = "waiting" | "active" | "live" | "done"

export function meetingTone(status: MeetingStatus): StatusTone {
	if (status === MeetingStatus.Ready) return "active"
	if (status === MeetingStatus.Archived) return "done"
	return "waiting"
}

/** An agenda item for the board; a pending item with advance voting running counts as active. */
export function itemTone(state: AgendaItemState, advanceOpen = false): StatusTone {
	if (state === AgendaItemState.Open) return "live"
	if (state === AgendaItemState.Closed) return "done"
	return advanceOpen ? "active" : "waiting"
}

/** An agenda item for a voter. */
export function ballotTone(status: BallotItemStatus): StatusTone {
	if (status === BallotItemStatus.Open) return "live"
	if (status === BallotItemStatus.Voted) return "done"
	return "waiting"
}
