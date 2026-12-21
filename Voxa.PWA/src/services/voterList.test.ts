import { describe, expect, it } from "vitest"
import { MailDelivery, type VoterListModel, type VoterModel } from "@/logic/api"
import { withVoter } from "@/services/voterList"

function voter(id: string, changes: Partial<VoterModel> = {}): VoterModel {
	return {
		id,
		name: `Lid ${id}`,
		email: `${id}@example.org`,
		guardianName: null,
		codeSent: false,
		checkedIn: false,
		mailDelivery: MailDelivery.None,
		mailError: null,
		votedItemIds: [],
		proxyHolderId: null,
		...changes,
	}
}

const list: VoterListModel = {
	total: 3,
	viaGuardian: 0,
	withoutEmail: 1,
	codesSent: 1,
	checkedIn: 0,
	deliveryTracking: true,
	undelivered: 1,
	codesReset: 2,
	proxies: 0,
	proxyMaxPerHolder: 1,
	voters: [
		voter("a", { codeSent: true, mailDelivery: MailDelivery.Failed, votedItemIds: ["item-1"] }),
		voter("b", { email: null }),
		voter("c"),
	],
}

describe("withVoter", () => {
	it("replaces the member and counts the totals again", () => {
		const updated = withVoter(list, voter("b", { email: "b@example.org", codeSent: true, checkedIn: true }))

		expect(updated.voters.map((v) => v.id)).toEqual(["a", "b", "c"])
		expect(updated.voters[1]?.checkedIn).toBe(true)
		expect(updated).toMatchObject({
			total: 3,
			withoutEmail: 0,
			codesSent: 2,
			checkedIn: 1,
			undelivered: 1,
			codesReset: 2,
		})
	})

	it("keeps the items the member's code already voted on", () => {
		const updated = withVoter(list, voter("a", { codeSent: true, checkedIn: true, mailDelivery: MailDelivery.Failed }))

		expect(updated.voters[0]?.votedItemIds).toEqual(["item-1"])
		expect(list.voters[0]?.checkedIn).toBe(false)
	})

	it("counts the members who vote through another member by proxy", () => {
		const updated = withVoter(list, voter("c", { proxyHolderId: "a" }))

		expect(updated.proxies).toBe(1)
		expect(updated.proxyMaxPerHolder).toBe(1)
	})
})
