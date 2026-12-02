<template>
	<v-skeleton-loader v-if="!live" type="heading, card, table" />
	<template v-else>
		<meeting-phases :meeting="live.meeting" phase="live">
			<template #action>
				<v-btn color="primary" size="large" prepend-icon="mdi-monitor" :href="hallUrl" target="_blank">{{
					$t("board.live.openScreen")
				}}</v-btn>
			</template>
		</meeting-phases>
		<div class="d-flex flex-wrap align-center ga-2 mb-4">
			<status-chip :tone="live.advanceOpenNow ? 'active' : 'live'">{{
				live.advanceOpenNow ? $t("board.live.advanceRunning") : $t("board.live.live")
			}}</status-chip>
			<span v-if="live.meeting.status === MeetingStatus.Draft" class="text-body-medium text-medium-emphasis">{{
				$t("board.live.noCodesYet")
			}}</span>
		</div>

		<v-row>
			<v-col cols="12" md="8">
				<!-- The item that is open right now: what the chair needs during the meeting. -->
				<v-card v-if="openItem && !archived" color="primary" :border="false" class="pa-5 mb-4">
					<div class="voxa-numbered mb-4">
						<span class="voxa-jersey voxa-jersey--on-primary voxa-live__number" aria-hidden="true">{{
							openItem.position
						}}</span>
						<div>
							<h2 class="voxa-heading text-headline-small">{{ openItem.title }}</h2>
							<div class="d-flex align-center text-body-medium mt-1" style="opacity: 0.85">
								<span class="voxa-live-dot" aria-hidden="true" />{{
									$t("board.live.nowOpen", { n: openItem.position })
								}}
							</div>
						</div>
					</div>
					<div class="d-flex align-baseline ga-2 mb-2">
						<span class="voxa-jersey-plain text-accent" style="font-size: 3rem">{{ openItem.ballots.total }}</span>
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
					<!-- On a phone the same action sits in the bar at the bottom of the screen. -->
					<v-btn
						v-if="!smAndDown"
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
							<v-list-item class="py-3 voxa-live-item" :title="item.title">
								<template #prepend>
									<v-avatar
										:color="item.state === AgendaItemState.Open ? 'primary' : undefined"
										:variant="item.state === AgendaItemState.Open ? 'flat' : 'tonal'"
										size="32"
										class="text-title-small voxa-jersey-plain"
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
										v-if="!archived && !smAndDown"
										icon="mdi-link-variant"
										variant="text"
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
										variant="outlined"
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
			<v-col cols="12" md="4">
				<v-card class="pa-5 text-center">
					<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.live.qrTitle") }}</h2>
					<div class="d-flex justify-center mb-2"><qr-code :value="origin" :size="180" /></div>
					<p class="voxa-heading text-primary">{{ host }}</p>
				</v-card>
				<p class="text-body-medium text-medium-emphasis mt-2 mb-4">{{ $t("board.live.qrHelp") }}</p>
				<v-card class="pa-5">
					<v-skeleton-loader v-if="!voterList" type="list-item-two-line@2" />
					<check-in-panel
						v-else
						:meeting="live.meeting"
						:list="voterList"
						@checked-in="checkedIn"
						@changed="voters.load()" />
				</v-card>
			</v-col>
		</v-row>
		<board-action-bar v-if="phoneAction">
			<v-btn
				color="primary"
				size="x-large"
				block
				:loading="busy === phoneAction.item.id"
				@click="toggle(phoneAction.item.id, phoneAction.open)"
				>{{ phoneAction.label }}</v-btn
			>
		</board-action-bar>
		<v-snackbar v-model="snackbar" timeout="4000">{{ snackbarText }}</v-snackbar>
	</template>
</template>

<script setup lang="ts">
import StatusChip from "@/components/StatusChip.vue"
import { itemTone } from "@/services/statusTone"
import { computed, onMounted, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter } from "vue-router"
import { useDisplay } from "vuetify"
import BoardActionBar from "@/components/BoardActionBar.vue"
import CheckInPanel from "@/components/CheckInPanel.vue"
import MeetingPhases from "@/components/MeetingPhases.vue"
import QrCode from "@/components/QrCode.vue"
import {
	AgendaItemState,
	MeetingStatus,
	type CheckInResultModel,
	type LiveItemModel,
	type LiveModel,
} from "@/logic/api"
import { normalizeApiError } from "@/logic/ApiError"
import { copyText, hallItemUrl } from "@/services/hallLink"
import { useApi } from "@/services/useApi"
import { useLoader } from "@/services/useLoader"
import { withVoter } from "@/services/voterList"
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
const { smAndDown } = useDisplay()
// The member list for signing in at the door; it changes only when someone is signed in, so it is not polled.
const voters = useLoader(async () => (await api.admin.adminMeetingsVotersList(props.id)).data)
const voterList = computed(() => voters.data.value)

const router = useRouter()

onMounted(() => void voters.load())

// An archived meeting has its results under Afterwards.
watch(archived, (value) => {
	if (value) void router.replace({ name: "after", params: { id: props.id } })
})

/**
 * A member signed in at the door. Only that member changes, so the list is updated in place; the meeting is loaded
 * again only when this first code makes it ready to open items.
 */
function checkedIn(result: CheckInResultModel): void {
	if (voters.data.value) voters.data.value = withVoter(voters.data.value, result.voter)
	if (result.codeIssued && live.value?.meeting.status !== MeetingStatus.Ready) void load()
}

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

/** On a phone the one thing the chair does next: close the open item, else open the next one. */
const phoneAction = computed(() => {
	if (archived.value || live.value?.meeting.status !== MeetingStatus.Ready) return null
	if (openItem.value)
		return { item: openItem.value, open: false, label: t("board.live.closeItem", { n: openItem.value.position }) }
	const next = live.value.items.find((i) => i.state === AgendaItemState.Pending)
	return next ? { item: next, open: true, label: t("board.live.openItem", { n: next.position }) } : null
})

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
	.voxa-live__number {
		font-size: 4.5rem;
	}

	.voxa-live-item + .voxa-live-item {
		border-top: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
	}

	/* On a phone the button goes under the title, so the title keeps the full width. */
	@media (max-width: 599.98px) {
		.voxa-live-item {
			grid-template-areas: "prepend content" "prepend append";
			grid-template-columns: max-content minmax(0, 1fr);
		}

		.voxa-live-item > .v-list-item__append {
			justify-self: start;
			padding-top: 8px;
		}
	}

	/* Three small counters side by side, also on a phone. */

	.voxa-kpis {
		display: grid;
		grid-template-columns: repeat(3, minmax(0, 1fr));
		gap: 8px;
		hyphens: auto;
	}
}
</style>
