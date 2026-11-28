<template>
	<v-skeleton-loader v-if="!live" type="heading, card, table" />
	<template v-else>
		<v-btn variant="text" prepend-icon="mdi-arrow-left" class="px-0 mb-2" :to="{ name: 'meeting', params: { id } }">{{
			live.meeting.name
		}}</v-btn>
		<div class="d-flex flex-wrap align-center ga-2 mb-1">
			<h1 class="voxa-heading text-primary text-headline-small">
				{{ archived ? $t("board.live.resultsTitle") : $t("board.live.title") }}
			</h1>
			<status-chip v-if="!archived" :tone="live.advanceOpenNow ? 'active' : 'live'">{{
				live.advanceOpenNow ? $t("board.live.advanceRunning") : $t("board.live.live")
			}}</status-chip>
			<v-spacer />
			<v-btn
				v-if="!archived"
				variant="tonal"
				color="primary"
				prepend-icon="mdi-monitor"
				:href="hallUrl"
				target="_blank"
				>{{ $t("board.live.openScreen") }}</v-btn
			>
		</div>
		<p class="text-body-medium text-medium-emphasis mb-6">
			{{ formatDateTime(live.meeting.startsAt)
			}}<span v-if="live.meeting.location"> · {{ live.meeting.location }}</span>
		</p>

		<v-row>
			<v-col cols="12" md="8">
				<!-- The item that is open right now: what the chair needs during the meeting. -->
				<v-card v-if="openItem && !archived" color="primary" :border="false" class="pa-5 mb-4">
					<div class="d-flex align-center text-body-medium mb-1" style="opacity: 0.85">
						<span class="voxa-live-dot" aria-hidden="true" />{{ $t("board.live.nowOpen", { n: openItem.position }) }}
					</div>
					<h2 class="voxa-heading text-headline-small mb-3">{{ openItem.title }}</h2>
					<div class="d-flex align-baseline ga-2 mb-2">
						<span class="voxa-heading" style="font-size: 3rem; line-height: 1">{{ openItem.ballots.total }}</span>
						<span class="text-body-large" style="opacity: 0.85">{{
							$t("board.live.ofVoted", { total: live.meeting.codesIssued })
						}}</span>
					</div>
					<v-progress-linear
						:model-value="turnout(openItem.ballots.total)"
						color="accent"
						bg-color="on-primary"
						height="8"
						rounded
						class="mb-4"
						aria-hidden="true" />
					<v-btn
						color="surface"
						size="large"
						block
						:loading="busy === openItem.id"
						@click="toggle(openItem.id, false)"
						>{{ $t("board.live.closeVoting") }}</v-btn
					>
				</v-card>

				<div class="voxa-kpis mb-4">
					<v-card v-for="kpi in kpis" :key="kpi.label" class="pa-3">
						<div class="voxa-heading text-primary" style="font-size: 1.6rem">{{ kpi.value }}</div>
						<div class="text-body-small text-medium-emphasis">{{ kpi.label }}</div>
					</v-card>
				</div>

				<v-card>
					<div class="d-flex flex-wrap align-center ga-2 px-4 pt-4 pb-2">
						<h2 class="text-title-medium font-weight-bold">{{ $t("board.item.section") }}</h2>
						<v-spacer />
						<span class="text-body-small text-medium-emphasis">{{ $t("board.live.hidden") }}</span>
					</div>
					<v-list class="py-0 voxa-wrap">
						<template v-for="item in live.items" :key="item.id">
							<v-divider />
							<v-list-item class="py-3" :title="item.title">
								<template #prepend>
									<v-avatar
										:color="item.state === AgendaItemState.Open ? 'primary' : undefined"
										:variant="item.state === AgendaItemState.Open ? 'flat' : 'tonal'"
										size="32"
										class="text-title-small"
										>{{ item.position }}</v-avatar
									>
								</template>
								<div class="d-flex flex-wrap align-center ga-2 mt-1">
									<status-chip :tone="itemTone(item.state, live.advanceOpenNow && item.advanceVoting)">
										{{ stateLabel(item) }}
									</status-chip>
									<span class="text-body-small text-medium-emphasis">{{
										$t("board.live.turnout", { n: item.ballots.total, total: live.meeting.codesIssued })
									}}</span>
								</div>
								<template #append>
									<v-btn
										v-if="!archived"
										icon="mdi-link-variant"
										variant="text"
										size="small"
										class="me-1"
										:aria-label="$t('board.item.copyScreenLink')"
										:title="$t('board.item.copyScreenLink')"
										@click="copyScreenLink(item)" />
									<v-btn
										v-if="!archived && item.state === AgendaItemState.Open"
										color="primary"
										:loading="busy === item.id"
										@click="toggle(item.id, false)"
										>{{ $t("board.live.close") }}</v-btn
									>
									<v-btn
										v-else-if="!archived && item.state === AgendaItemState.Pending"
										variant="tonal"
										color="primary"
										:loading="busy === item.id"
										@click="toggle(item.id, true)"
										>{{ $t("board.live.open") }}</v-btn
									>
									<v-btn
										v-else-if="item.state === AgendaItemState.Closed"
										variant="text"
										color="primary"
										:to="{ name: 'result', params: { id: item.id } }"
										>{{ $t("board.live.result") }}</v-btn
									>
								</template>
							</v-list-item>
						</template>
					</v-list>
				</v-card>
			</v-col>
			<v-col v-if="!archived" cols="12" md="4">
				<v-card class="pa-5 text-center">
					<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.live.qrTitle") }}</h2>
					<div class="d-flex justify-center mb-2"><qr-code :value="origin" :size="180" /></div>
					<p class="voxa-heading text-primary">{{ host }}</p>
				</v-card>
				<p class="text-body-small text-medium-emphasis mt-4">{{ $t("board.live.secrecy") }}</p>
			</v-col>
		</v-row>
		<v-snackbar v-model="snackbar" timeout="4000">{{ snackbarText }}</v-snackbar>
	</template>
</template>

<script setup lang="ts">
import StatusChip from "@/components/StatusChip.vue"
import { itemTone } from "@/services/statusTone"
import { computed, ref } from "vue"
import { useI18n } from "vue-i18n"
import QrCode from "@/components/QrCode.vue"
import { AgendaItemState, MeetingStatus, type LiveItemModel, type LiveModel } from "@/logic/api"
import { normalizeApiError } from "@/logic/ApiError"
import { formatDateTime } from "@/services/format"
import { copyText, hallItemUrl } from "@/services/hallLink"
import { useApi } from "@/services/useApi"
import { usePolling } from "@/services/usePolling"

const props = defineProps<{ id: string }>()
const api = useApi()
const { t } = useI18n()
const live = ref<LiveModel | null>(null)
const busy = ref<string | null>(null)
const snackbar = ref(false)
const snackbarText = ref("")
const origin = window.location.origin
const host = window.location.host
const hallUrl = computed(() => `/hall/${props.id}`)
const archived = computed(() => live.value?.meeting.status === MeetingStatus.Archived)

async function load(): Promise<void> {
	try {
		live.value = (await api.admin.adminMeetingsLiveList(props.id)).data
	} catch (error) {
		snackbarText.value = t(normalizeApiError(error).messageKey)
		snackbar.value = true
	}
}

usePolling(load, 3000)

const openItem = computed(() => live.value?.items.find((i) => i.state === AgendaItemState.Open))

const kpis = computed(() => {
	const value = live.value
	if (!value) return []
	const closed = value.items.filter((i) => i.state === AgendaItemState.Closed).length
	return [
		{ label: t("board.live.kpiEligible"), value: String(value.meeting.codesIssued) },
		{ label: t("board.live.kpiUsed"), value: String(value.meeting.codesUsed) },
		{ label: t("board.live.kpiClosedOf"), value: `${closed} / ${value.items.length}` },
	]
})

async function copyScreenLink(item: LiveItemModel): Promise<void> {
	const url = hallItemUrl(props.id, item.id)
	snackbarText.value = (await copyText(url))
		? t("board.item.screenLinkCopied", { n: item.position })
		: t("board.item.screenLinkFailed", { url })
	snackbar.value = true
}

function turnout(n: number): number {
	const total = live.value?.meeting.codesIssued ?? 0
	return total ? (n / total) * 100 : 0
}

function stateLabel(item: LiveItemModel): string {
	if (item.state === AgendaItemState.Pending && live.value?.advanceOpenNow && item.advanceVoting)
		return t("board.live.stateAdvance")
	return t(`board.live.state.${item.state}`)
}

async function toggle(itemId: string, open: boolean): Promise<void> {
	busy.value = itemId
	try {
		if (open) await api.admin.adminItemsOpenCreate(itemId)
		else await api.admin.adminItemsCloseCreate(itemId)
		await load()
	} catch (error) {
		const normalized = normalizeApiError(error)
		snackbarText.value = normalized.problem?.detail ?? t(normalized.messageKey)
		snackbar.value = true
	} finally {
		busy.value = null
	}
}
</script>

<style>
@layer app {
	/* Three small counters side by side, also on a phone. */
	.voxa-kpis {
		display: grid;
		grid-template-columns: repeat(3, minmax(0, 1fr));
		gap: 8px;
		hyphens: auto;
	}
}
</style>
