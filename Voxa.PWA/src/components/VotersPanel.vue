<template>
	<v-card class="pa-5">
		<h2 class="text-title-medium font-weight-bold mb-1">4. {{ $t("board.voters.section") }}</h2>
		<p class="text-body-medium text-medium-emphasis mb-4">{{ $t("board.voters.lead") }}</p>

		<v-skeleton-loader v-if="loader.loading.value && !list" type="list-item-two-line@3" />
		<template v-else-if="list">
			<div class="d-flex flex-wrap ga-6 mb-4">
				<div>
					<div class="text-h5 text-primary">{{ list.total }}</div>
					<div class="text-body-small">{{ $t("board.voters.total") }}</div>
				</div>
				<div>
					<div class="text-h5 text-primary">{{ list.viaGuardian }}</div>
					<div class="text-body-small">{{ $t("board.voters.viaGuardian") }}</div>
				</div>
				<div>
					<div class="text-h5 text-primary">{{ list.withoutEmail }}</div>
					<div class="text-body-small">{{ $t("board.voters.withoutEmail") }}</div>
				</div>
				<div>
					<div class="text-h5 text-primary">{{ list.codesSent }}</div>
					<div class="text-body-small">{{ $t("board.voters.sent") }}</div>
				</div>
				<div v-if="list.deliveryTracking && list.codesSent">
					<div class="text-h5 text-primary">{{ delivered }}</div>
					<div class="text-body-small">{{ $t("board.voters.delivered") }}</div>
				</div>
			</div>

			<v-alert v-if="list.undelivered" type="warning" variant="tonal" class="mb-4">
				{{ $t("board.voters.undelivered", { n: list.undelivered }, list.undelivered) }}
			</v-alert>
			<p v-if="list.codesReset" class="text-body-small text-medium-emphasis mb-4">
				{{ $t("board.voters.codesReset", { n: list.codesReset }, list.codesReset) }}
			</p>

			<div v-if="!list.codesSent" class="d-flex flex-wrap ga-2 mb-2">
				<v-btn
					variant="tonal"
					color="primary"
					prepend-icon="mdi-file-delimited-outline"
					:loading="busy === 'csv'"
					@click="fileInput?.click()"
					>{{ $t("board.voters.fromCsv") }}</v-btn
				>
				<input ref="fileInput" type="file" accept=".csv,text/csv,text/plain" hidden @change="importCsv" />
			</div>
			<p v-if="!list.codesSent" class="text-body-small text-medium-emphasis mb-4">{{ $t("board.voters.csvHelp") }}</p>

			<v-alert
				v-if="importResult"
				type="success"
				variant="tonal"
				class="mb-4"
				closable
				@click:close="importResult = null">
				{{
					$t("board.voters.imported", {
						n: importResult.imported,
						guardian: importResult.viaGuardian,
						noEmail: importResult.withoutEmail,
					})
				}}
				<div v-if="importResult.skipped.length" class="text-body-small mt-1">
					{{ $t("board.voters.skipped") }} {{ importResult.skipped.join(", ") }}
				</div>
			</v-alert>

			<v-expansion-panels variant="accordion" class="mb-4">
				<v-expansion-panel :title="$t('board.voters.list', { n: list.total })">
					<v-expansion-panel-text>
						<div class="d-flex ga-2 mb-2">
							<v-text-field v-model="newVoter.name" :label="$t('board.voters.name')" density="compact" hide-details />
							<v-text-field v-model="newVoter.email" :label="$t('board.voters.email')" density="compact" hide-details />
							<v-btn :disabled="!newVoter.name" :loading="busy === 'add'" @click="addVoter">{{
								$t("common.add")
							}}</v-btn>
						</div>
						<v-table density="compact">
							<tbody>
								<tr v-for="voter in list.voters" :key="voter.id">
									<td class="py-1">
										<div>
											{{ voter.name }}
											<v-icon
												v-if="voter.checkedIn"
												icon="mdi-account-check"
												color="success"
												size="small"
												class="ml-1"
												role="img"
												:aria-label="$t('board.checkIn.isPresent')"
												:title="$t('board.checkIn.isPresent')" />
										</div>
										<div class="text-body-small text-medium-emphasis text-break">
											{{ voter.email ?? $t("board.voters.noEmail") }}
											<span v-if="voter.guardianName">
												({{ $t("board.voters.guardian", { name: voter.guardianName }) }})</span
											>
										</div>
										<div v-if="voter.votedItemIds.length" class="text-body-small text-success">
											<v-icon icon="mdi-vote-outline" size="x-small" class="mr-1" />{{
												$t("board.voters.votedOn", { items: votedItems(voter) })
											}}
										</div>
									</td>
									<td class="text-right text-no-wrap">
										<template v-if="voter.codeSent">
											<v-tooltip :text="deliveryLook(voter).label" location="start">
												<template #activator="{ props: tip }">
													<v-icon
														v-bind="tip"
														:icon="deliveryLook(voter).icon"
														:color="deliveryLook(voter).color"
														:aria-label="deliveryLook(voter).label"
														role="img" />
												</template>
											</v-tooltip>
											<v-btn
												v-if="voter.mailDelivery === MailDelivery.Failed"
												size="small"
												variant="tonal"
												color="error"
												class="ml-2"
												prepend-icon="mdi-email-sync-outline"
												@click="openReset(voter)"
												>{{ $t("board.voters.resend") }}</v-btn
											>
											<v-btn
												v-else
												icon="mdi-lock-reset"
												size="small"
												variant="text"
												class="ml-1"
												:aria-label="$t('board.voters.resetFor', { name: voter.name })"
												:title="$t('board.voters.reset')"
												@click="openReset(voter)" />
										</template>
										<v-btn
											v-else
											icon="mdi-delete-outline"
											size="small"
											variant="text"
											:aria-label="$t('common.delete')"
											@click="removeVoter(voter.id)" />
									</td>
								</tr>
							</tbody>
						</v-table>
					</v-expansion-panel-text>
				</v-expansion-panel>
			</v-expansion-panels>

			<h2 class="text-title-medium font-weight-bold mb-1">5. {{ $t("board.voters.codesSection") }}</h2>
			<p class="text-body-medium text-medium-emphasis mb-4">{{ $t("board.voters.codesLead") }}</p>
			<div class="d-flex flex-wrap ga-2 align-center mb-2">
				<v-text-field
					v-model="testEmail"
					:label="$t('board.voters.testEmail')"
					density="compact"
					hide-details
					style="max-width: 280px" />
				<v-btn variant="tonal" color="primary" :disabled="!testEmail" :loading="busy === 'test'" @click="sendTest">{{
					$t("board.voters.sendTest")
				}}</v-btn>
			</div>
			<div class="d-flex flex-wrap ga-2 mt-4">
				<v-btn
					color="primary"
					prepend-icon="mdi-email-fast-outline"
					:disabled="pending === 0"
					:loading="busy === 'send'"
					@click="confirmSend = true">
					{{ $t("board.voters.send", { n: pending }) }}
				</v-btn>
				<v-btn
					variant="tonal"
					color="primary"
					prepend-icon="mdi-printer-outline"
					:loading="busy === 'paper'"
					@click="paperDialog = true"
					>{{ $t("board.voters.paper") }}</v-btn
				>
			</div>
			<v-alert v-if="sendResult" :type="sendResult.failed ? 'warning' : 'success'" variant="tonal" class="mt-4">
				{{
					$t("board.voters.sendResult", {
						sent: sendResult.sent,
						failed: sendResult.failed,
						noEmail: sendResult.withoutEmail,
					})
				}}
			</v-alert>

			<v-divider class="my-6" />
			<check-in-panel :meeting="meeting" :list="list" @checked-in="checkedIn" @changed="loader.load()" />
		</template>

		<confirm-dialog
			v-model="confirmSend"
			:title="$t('board.voters.sendTitle')"
			:text="$t('board.voters.sendConfirm', { n: pending })"
			:confirm="$t('board.voters.sendNow')"
			@confirm="send" />

		<v-dialog v-model="paperDialog" max-width="520">
			<v-card :title="$t('board.voters.paperTitle')">
				<v-card-text>
					<template v-if="!paperCodes.length">
						<p class="mb-4">{{ $t("board.voters.paperText") }}</p>
						<v-text-field
							v-model.number="paperCount"
							type="number"
							min="1"
							:max="paperAvailable"
							:hint="$t('board.voters.paperAvailable', { n: paperAvailable })"
							persistent-hint
							:label="$t('board.voters.paperCount')" />
					</template>
					<template v-else>
						<v-alert type="warning" variant="tonal" class="mb-4">{{ $t("board.voters.paperOnce") }}</v-alert>
						<div class="voxa-paper">
							<div v-for="slip in paperCodes" :key="slip.code" class="voxa-slip">
								<div class="text-body-small">{{ meeting.name }}</div>
								<div class="text-body-medium font-weight-bold">{{ slip.name }}</div>
								<div class="voxa-heading" style="font-size: 1.4rem; letter-spacing: 0.15em">{{ slip.code }}</div>
								<div class="text-body-small">{{ origin }}</div>
							</div>
						</div>
					</template>
				</v-card-text>
				<v-card-actions>
					<v-spacer />
					<template v-if="!paperCodes.length">
						<v-btn variant="text" @click="paperDialog = false">{{ $t("common.cancel") }}</v-btn>
						<v-btn
							color="primary"
							variant="flat"
							:disabled="paperCount < 1 || paperCount > paperAvailable"
							:loading="busy === 'paper'"
							@click="createPaper"
							>{{ $t("board.voters.paperCreate") }}</v-btn
						>
					</template>
					<template v-else>
						<v-btn variant="text" prepend-icon="mdi-printer" @click="print">{{ $t("common.print") }}</v-btn>
						<v-btn color="primary" variant="flat" @click="closePaper">{{ $t("common.close") }}</v-btn>
					</template>
				</v-card-actions>
			</v-card>
		</v-dialog>
		<v-dialog v-model="resetDialog" max-width="520">
			<v-card v-if="resetVoter" :title="$t('board.voters.resetTitle', { name: resetVoter.name })">
				<v-card-text>
					<template v-if="!resetPaperCode">
						<template v-if="resetVoter.mailDelivery === MailDelivery.Failed">
							<p class="mb-2">{{ $t("board.voters.resetFailed") }}</p>
							<p v-if="resetVoter.mailError" class="text-body-small text-medium-emphasis mb-4">
								{{ $t("board.voters.resetReason", { reason: resetVoter.mailError }) }}
							</p>
						</template>
						<p class="text-body-medium mb-4">{{ $t("board.voters.resetText") }}</p>
						<v-radio-group v-model="resetMethod" :label="$t('board.voters.resetHow')" hide-details class="mb-2">
							<v-radio :value="CodeResetMethod.Mail" :label="$t('board.voters.resetByMail')" />
							<v-radio :value="CodeResetMethod.Paper" :label="$t('board.voters.resetOnPaper')" />
						</v-radio-group>
						<v-text-field
							v-if="resetMethod === CodeResetMethod.Mail"
							v-model="resetEmail"
							type="email"
							:label="$t('board.voters.resetEmail')"
							:hint="
								resetVoter.mailDelivery === MailDelivery.Failed
									? $t('board.voters.resetEmailHintFailed')
									: $t('board.voters.resetEmailHint')
							"
							persistent-hint />
					</template>
					<template v-else>
						<v-alert type="warning" variant="tonal" class="mb-4">{{ $t("board.voters.paperOnce") }}</v-alert>
						<div class="voxa-paper">
							<div class="voxa-slip">
								<div class="text-body-small">{{ meeting.name }}</div>
								<div class="text-body-medium font-weight-bold">{{ resetVoter.name }}</div>
								<div class="voxa-heading" style="font-size: 1.4rem; letter-spacing: 0.15em">{{ resetPaperCode }}</div>
								<div class="text-body-small">{{ origin }}</div>
							</div>
						</div>
					</template>
				</v-card-text>
				<v-card-actions>
					<v-spacer />
					<template v-if="!resetPaperCode">
						<v-btn variant="text" @click="resetDialog = false">{{ $t("common.cancel") }}</v-btn>
						<v-btn
							color="primary"
							variant="flat"
							:disabled="resetMethod === CodeResetMethod.Mail && !resetEmail"
							:loading="busy === 'reset'"
							@click="resetCode"
							>{{ $t("board.voters.resetNow") }}</v-btn
						>
					</template>
					<template v-else>
						<v-btn variant="text" prepend-icon="mdi-printer" @click="print">{{ $t("common.print") }}</v-btn>
						<v-btn color="primary" variant="flat" @click="resetDialog = false">{{ $t("common.close") }}</v-btn>
					</template>
				</v-card-actions>
			</v-card>
		</v-dialog>
		<v-snackbar v-model="snackbar" timeout="5000">{{ snackbarText }}</v-snackbar>
	</v-card>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from "vue"
import { useI18n } from "vue-i18n"
import CheckInPanel from "@/components/CheckInPanel.vue"
import ConfirmDialog from "@/components/ConfirmDialog.vue"
import { CodeResetMethod, MailDelivery, MeetingStatus } from "@/logic/api"
import type {
	CheckInResultModel,
	MeetingModel,
	PaperCodeModel,
	SendCodesResultModel,
	VoterImportResultModel,
	VoterModel,
} from "@/logic/api"
import { normalizeApiError } from "@/logic/ApiError"
import { useApi } from "@/services/useApi"
import { useLoader } from "@/services/useLoader"
import { withVoter } from "@/services/voterList"

const props = defineProps<{ meeting: MeetingModel }>()
const emit = defineEmits<{ changed: [] }>()
const api = useApi()
const { t } = useI18n()
const loader = useLoader(async () => (await api.admin.adminMeetingsVotersList(props.meeting.id)).data)
const list = computed(() => loader.data.value)
const pending = computed(() => list.value?.voters.filter((v) => !v.codeSent && v.email).length ?? 0)
/** One code per member: slips only for members without an email address who have no code yet. */
const paperAvailable = computed(() => list.value?.voters.filter((v) => !v.codeSent && !v.email).length ?? 0)
const delivered = computed(
	() => list.value?.voters.filter((v) => v.mailDelivery === MailDelivery.Delivered).length ?? 0
)
const busy = ref<string | null>(null)
const fileInput = ref<HTMLInputElement>()
const importResult = ref<VoterImportResultModel | null>(null)
const sendResult = ref<SendCodesResultModel | null>(null)
const newVoter = reactive({ name: "", email: "" })
const testEmail = ref("")
const confirmSend = ref(false)
const paperDialog = ref(false)
const paperCount = ref(1)
const paperCodes = ref<PaperCodeModel[]>([])
const snackbar = ref(false)
const snackbarText = ref("")
const origin = window.location.host
const resetDialog = ref(false)
const resetVoter = ref<VoterModel | null>(null)
const resetMethod = ref<CodeResetMethod>(CodeResetMethod.Mail)
const resetEmail = ref("")
const resetPaperCode = ref<string | null>(null)

/** The numbers of the agenda items a member voted on (never what they voted), in agenda order. */
function votedItems(voter: VoterModel): string {
	return props.meeting.items
		.filter((item) => voter.votedItemIds.includes(item.id))
		.map((item) => item.position)
		.join(", ")
}

/** How a voter's code mail is doing, as the mail provider reported it. */
function deliveryLook(voter: VoterModel): { icon: string; color: string | undefined; label: string } {
	switch (voter.mailDelivery) {
		case MailDelivery.Delivered:
			return { icon: "mdi-email-check-outline", color: "success", label: t("board.voters.deliveryDelivered") }
		case MailDelivery.Deferred:
			return { icon: "mdi-email-alert-outline", color: "warning", label: t("board.voters.deliveryDeferred") }
		case MailDelivery.Failed:
			return { icon: "mdi-email-remove-outline", color: "error", label: t("board.voters.deliveryFailed") }
		case MailDelivery.Sent:
			return list.value?.deliveryTracking
				? { icon: "mdi-email-fast-outline", color: undefined, label: t("board.voters.deliverySent") }
				: { icon: "mdi-check", color: "success", label: t("board.voters.sent") }
		default:
			// A paper code, or a mail sent before delivery was tracked.
			return { icon: "mdi-check", color: "success", label: t("board.voters.sent") }
	}
}

onMounted(async () => {
	await loader.load()
	paperCount.value = Math.max(1, paperAvailable.value)
})

async function act<T>(name: string, action: () => Promise<T>, done?: string): Promise<T | undefined> {
	busy.value = name
	try {
		const result = await action()
		if (done) {
			snackbarText.value = done
			snackbar.value = true
		}
		return result
	} catch (error) {
		const normalized = normalizeApiError(error)
		snackbarText.value = normalized.problem?.detail ?? t(normalized.messageKey)
		snackbar.value = true
		return undefined
	} finally {
		busy.value = null
	}
}

async function importCsv(event: Event): Promise<void> {
	const file = (event.target as HTMLInputElement).files?.[0]
	if (!file) return
	const csv = await file.text()
	;(event.target as HTMLInputElement).value = ""
	const result = await act(
		"csv",
		async () => (await api.admin.adminMeetingsVotersImportCreate(props.meeting.id, { csv })).data
	)
	if (result) {
		importResult.value = result
		await loader.load()
	}
}

async function addVoter(): Promise<void> {
	const added = await act("add", () =>
		api.admin.adminMeetingsVotersCreate(props.meeting.id, { name: newVoter.name, email: newVoter.email || null })
	)
	if (added) {
		newVoter.name = ""
		newVoter.email = ""
		await loader.load()
	}
}

async function removeVoter(id: string): Promise<void> {
	if (await act("remove", () => api.admin.adminMeetingsVotersDelete(id, String(props.meeting.id)))) await loader.load()
}

async function sendTest(): Promise<void> {
	await act(
		"test",
		() => api.admin.adminMeetingsVotersTestCreate(props.meeting.id, { email: testEmail.value }),
		t("board.voters.testSent")
	)
}

async function send(): Promise<void> {
	const result = await act("send", async () => (await api.admin.adminMeetingsVotersSendCreate(props.meeting.id)).data)
	if (result) {
		sendResult.value = result
		await loader.load()
		emit("changed")
	}
}

/**
 * A member signed in at the door. Only that member changes, so the list is updated in place instead of loaded again;
 * the meeting is loaded again only when this first code makes it ready to open items.
 */
function checkedIn(result: CheckInResultModel): void {
	if (loader.data.value) loader.data.value = withVoter(loader.data.value, result.voter)
	if (result.codeIssued && props.meeting.status !== MeetingStatus.Ready) emit("changed")
}

function openReset(voter: VoterModel): void {
	resetVoter.value = voter
	resetMethod.value = voter.email ? CodeResetMethod.Mail : CodeResetMethod.Paper
	resetEmail.value = voter.email ?? ""
	resetPaperCode.value = null
	resetDialog.value = true
}

async function resetCode(): Promise<void> {
	const voter = resetVoter.value
	if (!voter) return
	const method = resetMethod.value
	const result = await act(
		"reset",
		async () =>
			(
				await api.admin.adminMeetingsVotersResetCodeCreate(voter.id, String(props.meeting.id), {
					method,
					email: method === CodeResetMethod.Mail ? resetEmail.value : null,
				})
			).data,
		method === CodeResetMethod.Mail ? t("board.voters.resetMailed") : undefined
	)
	if (!result) return
	if (result.paperCode) {
		resetPaperCode.value = result.paperCode
	} else {
		resetDialog.value = false
	}
	await loader.load()
}

async function createPaper(): Promise<void> {
	const result = await act(
		"paper",
		async () => (await api.admin.adminMeetingsVotersPaperCreate(props.meeting.id, { count: paperCount.value })).data
	)
	if (result) {
		paperCodes.value = [...result.codes]
		await loader.load()
		emit("changed")
	}
}

function closePaper(): void {
	paperCodes.value = []
	paperDialog.value = false
}

function print(): void {
	window.print()
}
</script>

<style scoped>
.voxa-paper {
	display: grid;
	grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
	gap: 8px;
}

.voxa-slip {
	border: 1px dashed rgba(var(--v-border-color), 0.5);
	border-radius: 8px;
	padding: 10px 12px;
	text-align: center;
	break-inside: avoid;
}
</style>
