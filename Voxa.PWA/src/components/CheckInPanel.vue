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
					<v-chip v-if="member.checkedIn" color="success" variant="tonal" size="small" prepend-icon="mdi-account-check">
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
					<template v-if="!result">
						<p v-if="voter.codeSent" class="text-body-medium">{{ $t("board.checkIn.hasCode") }}</p>
						<template v-else>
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
						<v-alert v-if="action.error.value" type="error" variant="tonal" class="mt-4">
							{{ errorText }}
						</v-alert>
					</template>
					<template v-else-if="code">
						<v-alert type="warning" variant="tonal" class="mb-4">{{ $t("board.checkIn.scanOnce") }}</v-alert>
						<div class="voxa-slip">
							<div class="d-flex justify-center mb-2"><qr-code :value="link(code)" :size="200" /></div>
							<div class="text-body-small">{{ meeting.name }}</div>
							<div class="text-body-medium font-weight-bold">{{ voter.name }}</div>
							<div class="voxa-heading voxa-slip__code">{{ code }}</div>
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
						<teleport to="body">
							<receipt-slip
								v-if="receiptWidth"
								ref="receipt"
								:width="receiptWidth"
								:club-name="club.brand.clubName"
								:meeting="meeting"
								:voter-name="voter.name"
								:code="code"
								:link="link(code)"
								:host="host"
								:items="slipItems(items)" />
						</teleport>
					</template>
					<template v-else>
						<v-alert type="success" variant="tonal" class="mb-4">
							{{
								result.codeIssued
									? $t("board.checkIn.mailed", { email: result.voter.email })
									: $t("board.checkIn.signedIn")
							}}
						</v-alert>
						<p v-if="result.codeIssued" class="text-body-medium">{{ $t("board.checkIn.mailSlow") }}</p>
						<v-alert v-if="action.error.value" type="error" variant="tonal" class="mt-4">
							{{ errorText }}
						</v-alert>
					</template>
				</v-card-text>
				<v-card-actions>
					<v-spacer />
					<template v-if="!result">
						<v-btn variant="text" @click="dialog = false">{{ $t("common.cancel") }}</v-btn>
						<v-btn
							color="primary"
							variant="flat"
							:disabled="!voter.codeSent && method === CodeResetMethod.Mail && !email"
							:loading="action.pending.value"
							@click="signIn"
							>{{ $t("board.checkIn.confirm") }}</v-btn
						>
					</template>
					<template v-else>
						<v-btn
							v-if="!code && result.voter.codeSent"
							variant="text"
							prepend-icon="mdi-qrcode"
							:loading="action.pending.value"
							@click="toPaper"
							>{{ $t("board.checkIn.toPaper") }}</v-btn
						>
						<v-btn
							v-if="code"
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
import { printReceipt, slipItems, slipPrinters } from "@/services/receipt"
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
const action = useAsyncAction<CheckInResultModel | string | null>()
const search = ref<string | null>("")
const dialog = ref(false)
const voter = ref<VoterModel | null>(null)
const method = ref<CodeResetMethod>(CodeResetMethod.Mail)
const email = ref("")
const result = ref<CheckInResultModel | null>(null)
const code = ref<string | null>(null)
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

/** The voting page with the code filled in, as in the code mail, so scanning the QR opens it ready to vote. */
function link(value: string): string {
	return `${window.location.origin}/#code=${value.replaceAll("-", "")}`
}

function open(member: VoterModel): void {
	voter.value = member
	method.value = member.email ? CodeResetMethod.Mail : CodeResetMethod.Paper
	email.value = member.email ?? ""
	result.value = null
	code.value = null
	action.error.value = null
	dialog.value = true
}

async function signIn(): Promise<void> {
	const member = voter.value
	if (!member) return
	const chosen = method.value
	const done = await action.run(
		async () =>
			(
				await api.admin.adminMeetingsVotersCheckInCreate(member.id, String(props.meeting.id), {
					method: chosen,
					email: chosen === CodeResetMethod.Mail ? email.value : null,
				})
			).data
	)
	if (!done || typeof done === "string") return
	result.value = done
	code.value = done.paperCode
	search.value = ""
	emit("checkedIn", done)
}

/** The mail is slow or not on the member's phone: replace the code with one shown here; the mailed one stops working. */
async function toPaper(): Promise<void> {
	const member = voter.value
	if (!member) return
	const reset = await action.run(
		async () =>
			(
				await api.admin.adminMeetingsVotersResetCodeCreate(member.id, String(props.meeting.id), {
					method: CodeResetMethod.Paper,
					email: null,
				})
			).data.paperCode
	)
	if (typeof reset !== "string") return
	code.value = reset
	emit("changed")
}

function print(): void {
	const element = receipt.value?.root
	if (receiptWidth.value && element) printReceipt(element, receiptWidth.value)
	else window.print()
}
</script>
