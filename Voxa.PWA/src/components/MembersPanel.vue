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
									<div v-if="voter.proxyHolderId" class="text-body-medium">
										<v-icon icon="mdi-account-arrow-right-outline" size="small" class="mr-1" />{{
											$t("board.proxy.votesVia", { name: nameOf(voter.proxyHolderId) })
										}}
									</div>
									<div v-if="holdsFor(voter).length" class="text-body-medium">
										<v-icon icon="mdi-account-arrow-left-outline" size="small" class="mr-1" />{{
											$t("board.proxy.holds", {
												names: holdsFor(voter)
													.map((v) => v.name)
													.join(", "),
											})
										}}
									</div>
									<div v-if="voter.votedItemIds.length" class="text-body-medium text-success">
										<v-icon icon="mdi-vote-outline" size="small" class="mr-1" />{{
											$t("board.voters.votedOn", { items: votedItems(voter) })
										}}
									</div>
								</td>
								<td class="text-right text-no-wrap">
									<v-btn
										v-if="list.proxyMaxPerHolder > 0 || voter.proxyHolderId"
										icon="mdi-account-arrow-right-outline"
										variant="text"
										:color="voter.proxyHolderId ? 'primary' : undefined"
										:aria-label="$t('board.proxy.giveFor', { name: voter.name })"
										:title="$t('board.proxy.give')"
										@click="openProxy(voter)" />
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
		<v-dialog v-model="proxyDialog" max-width="520">
			<v-card v-if="proxyVoter" :title="$t('board.proxy.title', { name: proxyVoter.name })">
				<v-card-text>
					<template v-if="!proxyPaperCode">
						<p class="text-body-medium mb-4">{{ $t("board.proxy.lead", { name: proxyVoter.name }) }}</p>
						<v-alert v-if="!list.proxyMaxPerHolder && !proxyVoter.proxyHolderId" type="info" variant="tonal">
							{{ $t("board.proxy.off") }}
						</v-alert>
						<v-alert v-else-if="holdsFor(proxyVoter).length" type="info" variant="tonal">
							{{ $t("board.proxy.holdsAll", { name: proxyVoter.name }) }}
						</v-alert>
						<template v-else>
							<v-autocomplete
								v-model="proxyHolderId"
								:items="holderOptions"
								item-title="name"
								item-value="id"
								:label="$t('board.proxy.holder', { name: proxyVoter.name })"
								:hint="$t('board.proxy.holderHint', { max: list.proxyMaxPerHolder })"
								persistent-hint
								clearable
								class="mb-2" />
							<template v-if="proxyMoves">
								<p class="text-body-medium mt-4 mb-2">
									{{ $t("board.proxy.moveText", { name: proxyVoter.name, to: proxyTarget?.name }) }}
								</p>
								<v-radio-group v-model="proxyMethod" :label="$t('board.proxy.how')" hide-details class="mb-2">
									<v-radio :value="CodeResetMethod.Mail" :label="$t('board.proxy.byMail', { to: proxyTarget?.name })" />
									<v-radio :value="CodeResetMethod.Paper" :label="$t('board.voters.resetOnPaper')" />
								</v-radio-group>
								<v-text-field
									v-if="proxyMethod === CodeResetMethod.Mail"
									v-model="proxyEmail"
									type="email"
									:label="$t('board.voters.resetEmail')" />
							</template>
						</template>
					</template>
					<template v-else>
						<v-alert type="warning" variant="tonal" class="mb-4">{{ $t("board.voters.paperOnce") }}</v-alert>
						<div class="voxa-paper">
							<div class="voxa-slip">
								<div class="text-body-small">{{ meeting.name }}</div>
								<div class="text-body-medium font-weight-bold">{{ proxyVoter.name }}</div>
								<div v-if="proxyTarget && proxyTarget.id !== proxyVoter.id" class="text-body-small">
									{{ $t("board.proxy.votesVia", { name: proxyTarget.name }) }}
								</div>
								<div class="voxa-heading voxa-slip__code">{{ proxyPaperCode }}</div>
								<div class="text-body-small">{{ origin }}</div>
							</div>
						</div>
					</template>
				</v-card-text>
				<v-card-actions>
					<v-spacer />
					<template v-if="!proxyPaperCode">
						<v-btn variant="text" @click="proxyDialog = false">{{ $t("common.cancel") }}</v-btn>
						<v-btn
							color="primary"
							variant="flat"
							:disabled="
								proxyHolderId === (proxyVoter.proxyHolderId ?? null) ||
								(proxyMoves && proxyMethod === CodeResetMethod.Mail && !proxyEmail)
							"
							:loading="busy === 'proxy'"
							@click="saveProxy"
							>{{ $t(proxyHolderId ? "board.proxy.save" : "board.proxy.remove") }}</v-btn
						>
					</template>
					<template v-else>
						<v-btn variant="text" prepend-icon="mdi-printer" @click="print">{{ $t("common.print") }}</v-btn>
						<v-btn color="primary" variant="flat" @click="proxyDialog = false">{{ $t("common.close") }}</v-btn>
					</template>
				</v-card-actions>
			</v-card>
		</v-dialog>
		<v-snackbar v-model="snackbar" timeout="5000">{{ snackbarText }}</v-snackbar>
	</div>
</template>

<script setup lang="ts">
import { computed, reactive, ref, watch } from "vue"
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

const proxyDialog = ref(false)
const proxyVoter = ref<VoterModel | null>(null)
const proxyHolderId = ref<string | null>(null)
const proxyMethod = ref<CodeResetMethod>(CodeResetMethod.Mail)
const proxyEmail = ref("")
const proxyPaperCode = ref<string | null>(null)

function nameOf(id: string): string {
	return props.list.voters.find((v) => v.id === id)?.name ?? ""
}

/** The members this one votes for by proxy. */
function holdsFor(voter: VoterModel): VoterModel[] {
	return props.list.voters.filter((v) => v.proxyHolderId === voter.id)
}

/**
 * Who may vote for the member in the dialog: another member who did not give their own vote away and still has room
 * under the club's limit. The current holder always stays in the list.
 */
const holderOptions = computed(() => {
	const voter = proxyVoter.value
	if (!voter) return []
	return props.list.voters.filter(
		(v) =>
			v.id !== voter.id &&
			!v.proxyHolderId &&
			(v.id === voter.proxyHolderId ||
				holdsFor(v).filter((p) => p.id !== voter.id).length < props.list.proxyMaxPerHolder)
	)
})

/** Who votes with the member's code after saving: the chosen holder, or the member when the proxy is taken back. */
const proxyTarget = computed(() => {
	const voter = proxyVoter.value
	if (!voter) return null
	return proxyHolderId.value ? (props.list.voters.find((v) => v.id === proxyHolderId.value) ?? null) : voter
})

/** The member already has a code, so saving replaces it and sends the new one to whoever votes now. */
const proxyMoves = computed(
	() => !!proxyVoter.value?.codeSent && proxyHolderId.value !== (proxyVoter.value.proxyHolderId ?? null)
)

// A new code goes to the address of whoever votes with it now.
watch(proxyTarget, (target) => {
	proxyEmail.value = target?.email ?? ""
	proxyMethod.value = proxyEmail.value ? CodeResetMethod.Mail : CodeResetMethod.Paper
})

function openProxy(voter: VoterModel): void {
	proxyVoter.value = voter
	proxyHolderId.value = voter.proxyHolderId ?? null
	proxyEmail.value = proxyTarget.value?.email ?? ""
	proxyMethod.value = proxyEmail.value ? CodeResetMethod.Mail : CodeResetMethod.Paper
	proxyPaperCode.value = null
	proxyDialog.value = true
}

async function saveProxy(): Promise<void> {
	const voter = proxyVoter.value
	if (!voter) return
	const holderId = proxyHolderId.value
	const method = proxyMethod.value
	const result = await act(
		"proxy",
		async () =>
			(
				await api.admin.adminMeetingsVotersProxyUpdate(voter.id, String(props.meeting.id), {
					holderId,
					method,
					email: proxyMoves.value && method === CodeResetMethod.Mail ? proxyEmail.value : null,
				})
			).data,
		holderId ? t("board.proxy.saved") : t("board.proxy.removed", { name: voter.name })
	)
	if (!result) return
	if (result.paperCode) {
		proxyPaperCode.value = result.paperCode
	} else {
		proxyDialog.value = false
	}
	emit("changed")
}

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
