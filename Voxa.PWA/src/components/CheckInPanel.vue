<template>
	<div>
		<h2 class="text-title-medium font-weight-bold mb-1">{{ $t("board.checkIn.section") }}</h2>
		<p class="text-body-medium text-medium-emphasis mb-4">{{ $t("board.checkIn.lead") }}</p>
		<div class="voxa-counts mb-4">
			<div>
				<div class="voxa-counts__value">{{ list.checkedIn }}</div>
				<div class="voxa-counts__label">{{ $t("board.checkIn.present", { total: list.total }) }}</div>
			</div>
		</div>
		<v-text-field
			v-model="search"
			:label="$t('board.checkIn.search')"
			prepend-inner-icon="mdi-magnify"
			density="comfortable"
			clearable
			hide-details
			class="mb-2"
			style="max-width: 420px" />
		<v-list v-if="matches.length" density="compact" class="py-0">
			<v-list-item v-for="member in matches" :key="member.id" class="px-0">
				<v-list-item-title>{{ member.name }}</v-list-item-title>
				<v-list-item-subtitle class="text-break">
					{{ member.email ?? $t("board.voters.noEmail") }}
					<span v-if="member.guardianName"> ({{ $t("board.voters.guardian", { name: member.guardianName }) }})</span>
				</v-list-item-subtitle>
				<template #append>
					<v-chip
						v-if="member.proxyHolderId"
						variant="tonal"
						size="small"
						prepend-icon="mdi-account-arrow-right-outline">
						{{ $t("board.proxy.checkInVia", { name: nameOf(member.proxyHolderId) }) }}
					</v-chip>
					<v-chip
						v-else-if="member.checkedIn"
						color="success"
						variant="tonal"
						size="small"
						prepend-icon="mdi-account-check">
						{{ $t("board.checkIn.isPresent") }}
					</v-chip>
					<v-btn
						v-else
						color="primary"
						variant="tonal"
						prepend-icon="mdi-login"
						:aria-label="$t('board.checkIn.signInFor', { name: member.name })"
						@click="open(member)"
						>{{ $t("board.checkIn.signIn") }}</v-btn
					>
				</template>
			</v-list-item>
		</v-list>
		<p v-else-if="search" class="text-body-medium text-medium-emphasis">{{ $t("board.checkIn.noMatch") }}</p>

		<v-dialog v-model="dialog" max-width="480">
			<v-card v-if="voter" :title="$t('board.checkIn.title', { name: voter.name })">
				<v-card-text>
					<template v-if="!results.length">
						<p v-if="voter.codeSent" class="text-body-medium">{{ $t("board.checkIn.hasCode") }}</p>
						<p v-if="proxies.length" class="text-body-medium" :class="{ 'mt-2': voter.codeSent }">
							{{ $t("board.proxy.checkInAlso", { names: proxies.map((p) => p.name).join(", ") }) }}
						</p>
						<template v-if="needsCode">
							<v-radio-group v-model="method" :label="$t('board.checkIn.how')" hide-details class="mb-2">
								<v-radio :value="CodeResetMethod.Mail" :label="$t('board.checkIn.byMail')" />
								<v-radio :value="CodeResetMethod.Paper" :label="$t('board.checkIn.onPaper')" />
							</v-radio-group>
							<v-text-field
								v-if="method === CodeResetMethod.Mail"
								v-model="email"
								type="email"
								:label="$t('board.voters.resetEmail')"
								:hint="$t('board.checkIn.emailHint')"
								persistent-hint />
						</template>
						<div v-if="household.length" class="mt-4">
							<div class="text-label-large">{{ $t("board.checkIn.alsoFor") }}</div>
							<p class="text-body-small text-medium-emphasis">{{ $t("board.checkIn.alsoForHelp") }}</p>
							<v-checkbox
								v-for="member in household"
								:key="member.id"
								v-model="alsoIds"
								:value="member.id"
								:label="member.name"
								density="compact"
								hide-details />
						</div>
						<v-alert v-if="action.error.value" type="error" variant="tonal" class="mt-4">
							{{ errorText }}
						</v-alert>
					</template>
					<template v-else-if="slips.length">
						<v-alert type="warning" variant="tonal" class="mb-4">{{
							$t(slips.length > 1 ? "board.checkIn.scanOnceMany" : "board.checkIn.scanOnce")
						}}</v-alert>
						<div class="voxa-slip">
							<div class="d-flex justify-center mb-2"><qr-code :value="slipLink" :size="200" /></div>
							<div class="text-body-small">{{ meeting.name }}</div>
							<template v-for="slip in slips" :key="slip.code">
								<div class="text-body-medium font-weight-bold mt-1">{{ slip.name }}</div>
								<div class="voxa-heading voxa-slip__code">{{ slip.code }}</div>
							</template>
							<div class="text-body-small">{{ host }}</div>
						</div>
						<div class="mt-4">
							<div class="text-label-large mb-2">{{ $t("board.receipt.printer") }}</div>
							<v-btn-toggle
								v-model="preferences.slipPrinter"
								mandatory
								divided
								variant="outlined"
								density="comfortable"
								color="primary">
								<v-btn v-for="printer in slipPrinters" :key="printer" :value="printer">{{
									$t(`board.receipt.${printer}`)
								}}</v-btn>
							</v-btn-toggle>
						</div>
						<v-alert v-if="action.error.value" type="error" variant="tonal" class="mt-4">
							{{ errorText }}
						</v-alert>
						<teleport to="body">
							<receipt-slip
								v-if="receiptWidth"
								ref="receipt"
								:width="receiptWidth"
								:club-name="club.brand.clubName"
								:meeting="meeting"
								:codes="slips"
								:link="slipLink"
								:host="host"
								:items="slipItems(items)" />
						</teleport>
					</template>
					<template v-else>
						<v-alert type="success" variant="tonal" class="mb-4">
							{{ mailedTo ? $t("board.checkIn.mailed", { email: mailedTo }) : $t("board.checkIn.signedIn") }}
						</v-alert>
						<p v-if="mailedTo" class="text-body-medium">{{ $t("board.checkIn.mailSlow") }}</p>
						<v-alert v-if="action.error.value" type="error" variant="tonal" class="mt-4">
							{{ errorText }}
						</v-alert>
					</template>
				</v-card-text>
				<v-card-actions>
					<v-spacer />
					<template v-if="!results.length">
						<v-btn variant="text" @click="dialog = false">{{ $t("common.cancel") }}</v-btn>
						<v-btn
							color="primary"
							variant="flat"
							:disabled="needsCode && method === CodeResetMethod.Mail && !email"
							:loading="action.pending.value"
							@click="signIn"
							>{{ $t("board.checkIn.confirm") }}</v-btn
						>
					</template>
					<template v-else>
						<v-btn
							v-if="!slips.length && mailedVoters.length"
							variant="text"
							prepend-icon="mdi-qrcode"
							:loading="action.pending.value"
							@click="toPaper"
							>{{ $t("board.checkIn.toPaper") }}</v-btn
						>
						<v-btn
							v-if="slips.length"
							variant="text"
							:prepend-icon="receiptWidth ? 'mdi-printer-pos' : 'mdi-printer'"
							@click="print"
							>{{ $t("common.print") }}</v-btn
						>
						<v-btn color="primary" variant="flat" @click="dialog = false">{{ $t("common.close") }}</v-btn>
					</template>
				</v-card-actions>
			</v-card>
		</v-dialog>
	</div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue"
import { useI18n } from "vue-i18n"
import QrCode from "@/components/QrCode.vue"
import ReceiptSlip from "@/components/ReceiptSlip.vue"
import { CodeResetMethod } from "@/logic/api"
import type { CheckInResultModel, LiveItemModel, MeetingSummaryModel, VoterListModel, VoterModel } from "@/logic/api"
import { printReceipt, slipItems, slipPrinters, type SlipCode } from "@/services/receipt"
import { votingLink } from "@/services/votingCode"
import { useApi } from "@/services/useApi"
import { useAsyncAction } from "@/services/useAsyncAction"
import { useClubStore } from "@/store/ClubStore"
import { usePreferencesStore } from "@/store/PreferencesStore"

const props = defineProps<{
	meeting: Pick<MeetingSummaryModel, "id" | "name" | "startsAt">
	items: readonly Pick<LiveItemModel, "position" | "title" | "state">[]
	list: VoterListModel
}>()
const emit = defineEmits<{ checkedIn: [result: CheckInResultModel]; changed: [] }>()
const api = useApi()
const { t } = useI18n()
const action = useAsyncAction<unknown>()
const search = ref<string | null>("")
const dialog = ref(false)
const voter = ref<VoterModel | null>(null)
/** Others on the member's address not yet present, such as a parent's other children; signed in together when ticked. */
const household = ref<VoterModel[]>([])
const alsoIds = ref<string[]>([])
const method = ref<CodeResetMethod>(CodeResetMethod.Mail)
const email = ref("")
const results = ref<CheckInResultModel[]>([])
/** The codes shown here, one per member; one slip and one QR code hold them all. */
const slips = ref<SlipCode[]>([])
const host = window.location.host
const maxMatches = 8
const club = useClubStore()
const preferences = usePreferencesStore()
// The slip component exposes its root element, which printReceipt measures and prints.
const receipt = ref<{ root: HTMLElement | null } | null>(null)
/** The roll width when this device prints slips on a receipt printer, else null for an ordinary printer. */
const receiptWidth = computed(() => (preferences.slipPrinter === "a4" ? null : preferences.slipPrinter))

/** Members whose name contains the search text, those still to sign in first, so the door finds a name in a few letters. */
const matches = computed(() => {
	const text = (search.value ?? "").trim().toLocaleLowerCase()
	if (!text) return []
	return props.list.voters
		.filter((v) => v.name.toLocaleLowerCase().includes(text))
		.sort((a, b) => Number(a.checkedIn) - Number(b.checkedIn))
		.slice(0, maxMatches)
})

const errorText = computed(() => {
	const error = action.error.value
	return error ? (error.problem?.detail ?? t(error.messageKey)) : ""
})

/** The voting page with the codes filled in, as in the code mail, so scanning the QR opens it ready to vote with all. */
const slipLink = computed(() =>
	votingLink(
		window.location.origin,
		slips.value.map((s) => s.code)
	)
)

/** Where the code went by mail, when one did. */
const mailedTo = computed(
	() => results.value.find((r) => (r.codeIssued || r.proxies.length) && !r.paperCode)?.voter.email ?? null
)

/** The members whose code just went out by mail (also those voted for by proxy): the codes "Toon als QR-code" replaces. */
const mailedVoters = computed(() =>
	results.value.flatMap((r) => [
		...(r.voter.codeSent && !r.paperCode ? [r.voter] : []),
		...r.proxies.filter((p) => !p.paperCode).map((p) => p.voter),
	])
)

/** The members the member in the dialog votes for by proxy who have no code yet: they get it at this sign-in. */
const proxies = computed(() =>
	voter.value ? props.list.voters.filter((v) => v.proxyHolderId === voter.value?.id && !v.codeSent) : []
)

/** Whether signing in makes codes now: the member's own, or those of the members they vote for by proxy. */
const needsCode = computed(() => !!voter.value && (!voter.value.codeSent || proxies.value.length > 0))

function nameOf(id: string): string {
	return props.list.voters.find((v) => v.id === id)?.name ?? ""
}

function open(member: VoterModel): void {
	voter.value = member
	household.value = member.email
		? props.list.voters.filter(
				(v) => v.id !== member.id && v.email === member.email && !v.checkedIn && !v.proxyHolderId
			)
		: []
	alsoIds.value = household.value.map((v) => v.id)
	method.value = member.email ? CodeResetMethod.Mail : CodeResetMethod.Paper
	email.value = member.email ?? ""
	results.value = []
	slips.value = []
	action.error.value = null
	dialog.value = true
}

/** Signs in the member and the ticked members on the same address, one after the other, keeping what succeeded. */
async function signIn(): Promise<void> {
	const first = voter.value
	if (!first) return
	const members = [first, ...household.value.filter((v) => alsoIds.value.includes(v.id))]
	const chosen = method.value
	const done: CheckInResultModel[] = []
	await action.run(async () => {
		for (const member of members) {
			const result = (
				await api.admin.adminMeetingsVotersCheckInCreate(member.id, String(props.meeting.id), {
					method: chosen,
					email: chosen === CodeResetMethod.Mail ? email.value : null,
				})
			).data
			done.push(result)
			emit("checkedIn", result)
		}
	})
	if (!done.length) return
	results.value = done
	slips.value = done.flatMap((r) => [
		...(r.paperCode ? [{ name: r.voter.name, code: r.paperCode }] : []),
		...r.proxies.flatMap((p) =>
			p.paperCode ? [{ name: t("board.proxy.slipName", { name: p.voter.name }), code: p.paperCode }] : []
		),
	])
	search.value = ""
}

/** The mail is slow or not on the member's phone: replace the codes with ones shown here; the mailed ones stop working. */
async function toPaper(): Promise<void> {
	const mailed = mailedVoters.value
	const shown: SlipCode[] = []
	await action.run(async () => {
		for (const member of mailed) {
			const reset = await api.admin.adminMeetingsVotersResetCodeCreate(member.id, String(props.meeting.id), {
				method: CodeResetMethod.Paper,
				email: null,
			})
			const name = member.proxyHolderId ? t("board.proxy.slipName", { name: member.name }) : member.name
			if (reset.data.paperCode) shown.push({ name, code: reset.data.paperCode })
		}
	})
	if (shown.length) emit("changed")
	slips.value = shown
}

function print(): void {
	const element = receipt.value?.root
	if (receiptWidth.value && element) printReceipt(element, receiptWidth.value)
	else window.print()
}
</script>
