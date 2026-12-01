<template>
	<div>
		<div v-if="list.codesSent" class="voxa-counts mb-4">
			<div>
				<div class="voxa-counts__value">{{ list.codesSent }}</div>
				<div class="voxa-counts__label">{{ $t("board.voters.sent") }}</div>
			</div>
			<div v-if="list.deliveryTracking">
				<div class="voxa-counts__value">{{ delivered }}</div>
				<div class="voxa-counts__label">{{ $t("board.voters.delivered") }}</div>
			</div>
			<div v-if="pending">
				<div class="voxa-counts__value">{{ pending }}</div>
				<div class="voxa-counts__label">{{ $t("board.codes.notYet") }}</div>
			</div>
		</div>

		<v-alert v-if="list.undelivered" type="warning" variant="tonal" class="mb-4">
			{{ $t("board.voters.undelivered", { n: list.undelivered }, list.undelivered) }}
			{{ $t("board.codes.undeliveredWhere") }}
		</v-alert>
		<p v-if="list.codesReset" class="text-body-medium text-medium-emphasis mb-4">
			{{ $t("board.voters.codesReset", { n: list.codesReset }, list.codesReset) }}
		</p>

		<template v-if="pending">
			<h3 class="text-title-small font-weight-bold mb-1">{{ $t("board.codes.testTitle") }}</h3>
			<p class="text-body-medium text-medium-emphasis mb-2">{{ $t("board.codes.testText") }}</p>
			<form class="d-flex flex-wrap ga-2 align-center mb-6" @submit.prevent="sendTest">
				<v-text-field
					v-model="testEmail"
					type="email"
					autocomplete="email"
					:label="$t('board.voters.testEmail')"
					hide-details
					style="min-width: 240px; max-width: 360px" />
				<v-btn type="submit" size="large" variant="tonal" color="primary" :loading="busy === 'test'">{{
					$t("board.voters.sendTest")
				}}</v-btn>
			</form>
			<p v-if="testError" class="text-body-medium text-error mt-n4 mb-6">{{ testError }}</p>

			<h3 class="text-title-small font-weight-bold mb-1">{{ $t("board.codes.sendTitle") }}</h3>
			<p class="text-body-medium text-medium-emphasis mb-2">
				{{ $t("board.codes.sendText", { n: pending }, pending) }}
			</p>
		</template>
		<div class="d-flex flex-wrap ga-2">
			<v-btn
				v-if="pending"
				color="primary"
				size="large"
				prepend-icon="mdi-email-fast-outline"
				:loading="busy === 'send'"
				@click="confirmSend = true">
				{{ $t("board.voters.send", { n: pending }) }}
			</v-btn>
			<v-btn
				v-if="paperAvailable"
				variant="tonal"
				color="primary"
				size="large"
				prepend-icon="mdi-printer-outline"
				:loading="busy === 'paper'"
				@click="paperDialog = true"
				>{{ $t("board.codes.paper", { n: paperAvailable }) }}</v-btn
			>
		</div>
		<p v-if="!pending && !paperAvailable" class="text-body-medium">{{ $t("board.codes.allSent") }}</p>
		<v-alert v-if="sendResult" :type="sendResult.failed ? 'warning' : 'success'" variant="tonal" class="mt-4">
			{{
				$t("board.voters.sendResult", {
					sent: sendResult.sent,
					failed: sendResult.failed,
					noEmail: sendResult.withoutEmail,
				})
			}}
		</v-alert>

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
								<div class="voxa-heading voxa-slip__code">{{ slip.code }}</div>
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
		<v-snackbar v-model="snackbar" timeout="5000">{{ snackbarText }}</v-snackbar>
	</div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import ConfirmDialog from "@/components/ConfirmDialog.vue"
import { MailDelivery } from "@/logic/api"
import type { MeetingModel, PaperCodeModel, SendCodesResultModel, VoterListModel } from "@/logic/api"
import { normalizeApiError } from "@/logic/ApiError"
import { useApi } from "@/services/useApi"

/** Step 4 of preparing a meeting, when codes go out by email: a test mail, then the codes, plus paper codes. */
const props = defineProps<{ meeting: MeetingModel; list: VoterListModel }>()
const emit = defineEmits<{ changed: [] }>()
const api = useApi()
const { t } = useI18n()
const pending = computed(() => props.list.voters.filter((v) => !v.codeSent && v.email).length)
/** One code per member: slips only for members without an email address who have no code yet. */
const paperAvailable = computed(() => props.list.voters.filter((v) => !v.codeSent && !v.email).length)
const delivered = computed(() => props.list.voters.filter((v) => v.mailDelivery === MailDelivery.Delivered).length)
const busy = ref<string | null>(null)
const sendResult = ref<SendCodesResultModel | null>(null)
const testEmail = ref("")
const testError = ref("")
const confirmSend = ref(false)
const paperDialog = ref(false)
const paperCount = ref(Math.max(1, paperAvailable.value))
const paperCodes = ref<PaperCodeModel[]>([])
const snackbar = ref(false)
const snackbarText = ref("")
const origin = window.location.host

watch(paperAvailable, (n) => (paperCount.value = Math.max(1, n)))
watch(testEmail, () => (testError.value = ""))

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

async function sendTest(): Promise<void> {
	// The button stays usable; an empty address gets a reason instead of a silent, greyed-out button.
	if (!testEmail.value.trim()) {
		testError.value = t("board.codes.testEmpty")
		return
	}
	await act(
		"test",
		() => api.admin.adminMeetingsVotersTestCreate(props.meeting.id, { email: testEmail.value.trim() }),
		t("board.voters.testSent")
	)
}

async function send(): Promise<void> {
	const result = await act("send", async () => (await api.admin.adminMeetingsVotersSendCreate(props.meeting.id)).data)
	if (result) {
		sendResult.value = result
		emit("changed")
	}
}

async function createPaper(): Promise<void> {
	const result = await act(
		"paper",
		async () => (await api.admin.adminMeetingsVotersPaperCreate(props.meeting.id, { count: paperCount.value })).data
	)
	if (result) {
		paperCodes.value = [...result.codes]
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
