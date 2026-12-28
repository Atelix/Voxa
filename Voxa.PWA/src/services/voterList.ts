import { MailDelivery, type VoterListModel, type VoterModel } from "@/logic/api"

/**
 * The voter list with one member replaced, as the API answered after an action on that member, and its totals
 * counted again, so the board need not load the whole list after each check-in. The member keeps the items their
 * code already voted on: the answer leaves them out, and a code issued just now has none.
 */
export function withVoter(list: VoterListModel, voter: VoterModel): VoterListModel {
	const voters = list.voters.map((v) => (v.id === voter.id ? { ...voter, votedItemIds: v.votedItemIds } : v))
	return {
		...list,
		voters,
		total: voters.length,
		viaGuardian: voters.filter((v) => v.guardianName !== null).length,
		withoutEmail: voters.filter((v) => v.email === null).length,
		codesSent: voters.filter((v) => v.codeSent).length,
		checkedIn: voters.filter((v) => v.checkedIn).length,
		undelivered: voters.filter((v) => v.mailDelivery === MailDelivery.Failed).length,
		proxies: voters.filter((v) => v.proxyHolderId !== null).length,
	}
}
