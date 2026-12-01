<template>
	<div>
		<p class="text-body-medium text-medium-emphasis mb-4">{{ $t("board.voters.lead") }}</p>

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
		<p v-if="!list.codesSent" class="text-body-medium text-medium-emphasis mb-4">{{ $t("board.voters.csvHelp") }}</p>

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
			<div v-if="importResult.skipped.length" class="text-body-medium mt-1">
				{{ $t("board.voters.skipped") }} {{ importResult.skipped.join(", ") }}
			</div>
		</v-alert>

		<v-expansion-panels variant="accordion">
			<v-expansion-panel :title="$t('board.voters.list', { n: list.total })">
				<v-expansion-panel-text>
					<form class="d-flex flex-wrap ga-2 mb-2" @submit.prevent="addVoter">
						<v-text-field
							v-model="newVoter.name"
							:label="$t('board.voters.name')"
							hide-details
							style="min-width: 180px" />
						<v-text-field
							v-model="newVoter.email"
							type="email"
							:label="$t('board.voters.email')"
							hide-details
							style="min-width: 180px" />
						<v-btn type="submit" size="large" :disabled="!newVoter.name" :loading="busy === 'add'">{{
							$t("common.add")
						}}</v-btn>
					</form>
					<v-table>
						<tbody>
							<tr v-for="voter in list.voters" :key="voter.id">
								<td class="py-2">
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
									<div class="text-body-medium text-medium-emphasis text-break">
										{{ voter.email ?? $t("board.voters.noEmail") }}
										<span v-if="voter.guardianName">
											({{ $t("board.voters.guardian", { name: voter.guardianName }) }})</span
										>
									</div>
									<div v-if="voter.votedItemIds.length" class="text-body-medium text-success">
										<v-icon icon="mdi-vote-outline" size="small" class="mr-1" />{{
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
											variant="text"
											class="ml-1"
											:aria-label="$t('board.voters.resetFor', { name: voter.name })"
											:title="$t('board.voters.reset')"
											@click="openReset(voter)" />
									</template>
									<v-btn
										v-else
										icon="mdi-delete-outline"
										variant="text"
										:aria-label="$t('board.voters.removeFor', { name: voter.name })"
										@click="removeVoter(voter.id)" />
								</td>
							</tr>
						</tbody>
					</v-table>
				</v-expansion-panel-text>
			</v-expansion-panel>
		</v-expansion-panels>

		<v-dialog v-model="resetDialog" max-width="520">
			<v-card v-if="resetVoter" :title="$t('board.voters.resetTitle', { name: resetVoter.name })">
				<v-card-text>
					<template v-if="!resetPaperCode">
						<template v-if="resetVoter.mailDelivery === MailDelivery.Failed">
							<p class="mb-2">{{ $t("board.voters.resetFailed") }}</p>
							<p v-if="resetVoter.mailError" class="text-body-medium text-medium-emphasis mb-4">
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
								<div class="voxa-heading voxa-slip__code">{{ resetPaperCode }}</div>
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
	</div>
</template>

<script setup lang="ts">
import { reactive, ref } from "vue"
import { useI18n } from "vue-i18n"
import { CodeResetMethod, MailDelivery } from "@/logic/api"
import type { MeetingModel, VoterImportResultModel, VoterListModel, VoterModel } from "@/logic/api"
import { normalizeApiError } from "@/logic/ApiError"
import { useApi } from "@/services/useApi"

/** Step 3 of preparing a meeting: who may vote. Import the member list, add or remove members, reset a code. */
const props = defineProps<{ meeting: MeetingModel; list: VoterListModel }>()
const emit = defineEmits<{ changed: [] }>()
const api = useApi()
const { t } = useI18n()
const busy = ref<string | null>(null)
const fileInput = ref<HTMLInputElement>()
const importResult = ref<VoterImportResultModel | null>(null)
const newVoter = reactive({ name: "", email: "" })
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
			return props.list.deliveryTracking
				? { icon: "mdi-email-fast-outline", color: undefined, label: t("board.voters.deliverySent") }
				: { icon: "mdi-check", color: "success", label: t("board.voters.sent") }
		default:
			// A paper code, or a mail sent before delivery was tracked.
			return { icon: "mdi-check", color: "success", label: t("board.voters.sent") }
	}
}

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
		emit("changed")
	}
}

async function addVoter(): Promise<void> {
	if (!newVoter.name) return
	const added = await act("add", () =>
		api.admin.adminMeetingsVotersCreate(props.meeting.id, { name: newVoter.name, email: newVoter.email || null })
	)
	if (added) {
		newVoter.name = ""
		newVoter.email = ""
		emit("changed")
	}
}

async function removeVoter(id: string): Promise<void> {
	if (await act("remove", () => api.admin.adminMeetingsVotersDelete(id, String(props.meeting.id)))) emit("changed")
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
	emit("changed")
}

function print(): void {
	window.print()
}
</script>
