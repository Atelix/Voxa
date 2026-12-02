<template>
	<div class="px-4 pt-6">
		<v-skeleton-loader v-if="!session" type="heading, list-item-two-line@5" />

		<template v-else>
			<div class="d-flex align-center ga-2 mb-1">
				<h1 class="voxa-heading text-primary text-headline-small">{{ $t("items.title") }}</h1>
				<v-spacer />
				<status-chip v-if="session.phase === VotingPhase.Meeting" tone="live">{{ $t("items.live") }}</status-chip>
			</div>
			<p class="text-body-medium text-medium-emphasis mb-4">
				{{ $t("items.progress", { voted: voted, total: session.items.length }) }} {{ phaseText }}
			</p>

			<v-alert v-if="session.phase === VotingPhase.NotYetOpen" type="info" variant="tonal" class="mb-4">
				{{
					session.advanceOpensAt
						? $t("items.advanceOpens", { date: formatDate(session.advanceOpensAt) })
						: $t("items.meetingStarts", { date: formatDateTime(session.startsAt) })
				}}
			</v-alert>
			<v-alert v-else-if="session.phase === VotingPhase.Ended" type="success" variant="tonal" class="mb-4">{{
				$t("items.ended")
			}}</v-alert>

			<v-card>
				<v-list lines="two" class="py-0 voxa-wrap">
					<template v-for="(item, index) in session.items" :key="item.id">
						<v-divider v-if="index > 0" />
						<v-list-item
							:to="item.status === BallotItemStatus.Open ? { name: 'vote', params: { id: item.id } } : undefined"
							:title="item.title"
							class="py-3">
							<template #prepend>
								<v-avatar
									:color="avatarColor(item.status)"
									:variant="avatarColor(item.status) ? 'flat' : 'tonal'"
									size="36"
									class="text-title-small">
									<v-icon v-if="item.status === BallotItemStatus.Voted" icon="mdi-check" size="20" />
									<v-icon v-else-if="item.status === BallotItemStatus.Closed" icon="mdi-lock-outline" size="18" />
									<span v-else class="voxa-jersey-plain">{{ item.position }}</span>
								</v-avatar>
							</template>
							<div v-if="item.status === BallotItemStatus.Open" class="mt-1">
								<status-chip tone="live">{{ statusText(item) }}</status-chip>
							</div>
							<v-list-item-subtitle v-else class="mt-1">{{ statusText(item) }}</v-list-item-subtitle>
							<template v-if="item.status === BallotItemStatus.Open" #append>
								<v-icon icon="mdi-chevron-right" />
							</template>
						</v-list-item>
					</template>
				</v-list>
			</v-card>

			<section class="mt-6">
				<h2 class="text-title-medium mb-1">{{ $t("codes.title", voter.codes.length) }}</h2>
				<p class="text-body-medium text-medium-emphasis mb-3">
					{{ voter.codes.length > 1 ? $t("codes.several") : $t("codes.one") }}
				</p>
				<div class="d-flex flex-wrap ga-2 mb-3">
					<v-chip
						v-for="code in voter.codes"
						:key="code"
						color="primary-container"
						variant="flat"
						prepend-icon="mdi-key-outline"
						>{{ maskCode(code) }}</v-chip
					>
				</div>
				<form v-if="adding" @submit.prevent="add">
					<label for="voxa-extra-code" class="d-block text-body-medium font-weight-bold mb-2">{{
						$t("codes.addLabel")
					}}</label>
					<v-text-field
						id="voxa-extra-code"
						v-model="extra"
						class="voxa-code"
						placeholder="XXXX-XXXX-XXXX"
						autocomplete="one-time-code"
						autocapitalize="characters"
						spellcheck="false"
						maxlength="14"
						:error-messages="addError ? [addError] : []"
						@update:model-value="onExtraInput" />
					<div class="d-flex ga-2">
						<v-btn
							type="submit"
							color="primary"
							:loading="addAction.pending.value"
							:disabled="!isCompleteCode(extra)"
							>{{ $t("codes.add") }}</v-btn
						>
						<v-btn variant="text" @click="adding = false">{{ $t("codes.cancel") }}</v-btn>
					</div>
				</form>
				<v-btn v-else variant="text" color="primary" prepend-icon="mdi-plus" class="px-2" @click="adding = true">{{
					$t("codes.addAnother")
				}}</v-btn>
			</section>

			<p class="text-body-small text-medium-emphasis mt-6 text-center">{{ $t("items.refreshes") }}</p>

			<action-bar v-if="next">
				<v-btn color="primary" size="x-large" block :to="{ name: 'vote', params: { id: next.id } }">
					<span class="text-truncate">{{ $t("items.next", { title: next.title }) }}</span>
				</v-btn>
			</action-bar>
		</template>
	</div>
</template>

<script setup lang="ts">
import ActionBar from "@/components/ActionBar.vue"
import StatusChip from "@/components/StatusChip.vue"
import { computed, onMounted, ref } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter } from "vue-router"
import { BallotItemStatus, VotingPhase, type BallotItemModel } from "@/logic/api"
import { formatDate, formatDateTime } from "@/services/format"
import { useAsyncAction } from "@/services/useAsyncAction"
import { usePolling } from "@/services/usePolling"
import { formatCode, isCompleteCode, maskCode } from "@/services/votingCode"
import { useVoterStore } from "@/store/VoterStore"

const voter = useVoterStore()
const router = useRouter()
const { t } = useI18n()
const session = computed(() => voter.session)
/** The first open item that a code on this device can still vote on. */
const next = computed(() =>
	session.value?.items.find((i) => i.status === BallotItemStatus.Open && voter.openFor(i.id).length > 0)
)
const voted = computed(() => session.value?.items.filter((i) => i.status === BallotItemStatus.Voted).length ?? 0)

const phaseText = computed(() => {
	if (session.value?.phase === VotingPhase.Advance) return t("items.phaseAdvance")
	if (session.value?.phase === VotingPhase.Meeting) return t("items.phaseMeeting")
	return ""
})

onMounted(() => {
	if (!voter.signedIn) void router.replace({ name: "start" })
})

// New items open during the meeting; check every few seconds.
usePolling(async () => {
	await voter.refresh()
	if (!voter.signedIn) await router.replace({ name: "start" })
}, 5000)

function statusText(item: BallotItemModel): string {
	const open = voter.openFor(item.id).length
	if (item.status === BallotItemStatus.Open && open < voter.codes.length)
		return t("items.openCodes", { open, total: voter.codes.length })
	return t(`items.status.${item.status}`)
}

const adding = ref(false)
const extra = ref("")
const addAction = useAsyncAction<void>()
const addError = computed(() => {
	const error = addAction.error.value
	if (!error) return ""
	if (error.kind === "not-found" || (error.kind === "validation" && error.messageKey === "apiError.validation"))
		return t("start.unknownCode")
	if (error.kind === "rate-limited") return t("start.blocked")
	return t(error.messageKey)
})

function onExtraInput(value: string): void {
	extra.value = formatCode(value)
	addAction.error.value = null
}

async function add(): Promise<void> {
	await addAction.run(() => voter.addCode(extra.value))
	if (!addAction.error.value) {
		extra.value = ""
		adding.value = false
	}
}

function avatarColor(status: BallotItemStatus): string | undefined {
	if (status === BallotItemStatus.Open) return "primary"
	if (status === BallotItemStatus.Voted) return "success"
	return undefined
}
</script>
