<template>
	<v-skeleton-loader v-if="!live" type="heading, card, table" />
	<template v-else>
		<meeting-phases :meeting="live.meeting" phase="live" />
		<p v-if="live.meeting.status === MeetingStatus.Draft" class="text-body-medium text-medium-emphasis mb-4">
			{{ $t("board.live.noCodesYet") }}
		</p>

		<v-row>
			<v-col cols="12" md="8">
				<!-- First level: the one item the chair acts on now, with the one primary button of the screen. -->
				<v-card v-if="focus && !archived" class="pa-6 mb-8">
					<div class="text-label-large text-medium-emphasis">
						<span v-if="focus.open" class="voxa-live-dot" aria-hidden="true" />{{
							$t(focus.open ? "board.live.nowOpen" : "board.live.nextUp", {
								n: focus.item.position,
								total: live.items.length,
							})
						}}
					</div>
					<div class="d-flex flex-wrap align-end justify-space-between ga-4 mt-2">
						<h2 class="voxa-heading text-headline-medium" style="min-width: 0">{{ focus.item.title }}</h2>
						<div v-if="focus.open" class="text-md-end">
							<div class="voxa-heading text-primary voxa-live__count">
								{{ focus.item.ballots.total }} / {{ live.meeting.codesIssued }}
							</div>
							<div class="text-body-medium text-medium-emphasis">{{ $t("board.live.voted") }}</div>
						</div>
					</div>
					<v-progress-linear
						v-if="focus.open"
						:model-value="turnout(focus.item.ballots.total)"
						color="primary"
						height="8"
						rounded
						class="mt-6"
						aria-hidden="true" />
					<p v-else-if="live.advanceOpenNow" class="text-body-medium text-medium-emphasis mt-2">
						{{ $t("board.live.advanceRunning") }}
					</p>
					<!-- On a phone the same action sits in the bar at the bottom of the screen. -->
					<v-btn
						v-if="!smAndDown"
						color="primary"
						size="large"
						class="mt-6"
						:loading="busy === focus.item.id"
						@click="toggle(focus.item.id, !focus.open)"
						>{{ focus.open ? $t("board.live.closeVoting") : $t("board.live.open") }}</v-btn
					>
				</v-card>

				<!-- Second level: the agenda, quiet rows with only the next step as a button. -->
				<div class="d-flex flex-wrap align-baseline ga-2 mb-4">
					<h2 class="text-title-large font-weight-bold">{{ $t("board.item.section") }}</h2>
					<v-spacer />
					<span class="text-body-small text-medium-emphasis">{{ $t("board.live.hidden") }}</span>
				</div>
				<v-card>
					<v-list class="py-0 voxa-wrap">
						<v-list-item
							v-for="item in live.items"
							:key="item.id"
							class="py-4 voxa-live-item"
							:class="{ 'voxa-live-item--current': item.state === AgendaItemState.Open }">
							<template #prepend>
								<span
									class="voxa-heading text-title-medium voxa-live-item__n"
									:class="item.state === AgendaItemState.Open ? 'text-primary' : 'text-medium-emphasis'"
									>{{ item.position }}</span
								>
							</template>
							<v-list-item-title
								class="text-body-large"
								:class="{ 'font-weight-bold': item.state === AgendaItemState.Open }"
								>{{ item.title }}</v-list-item-title
							>
							<div class="text-body-medium text-medium-emphasis">
								{{ stateLabel(item)
								}}<span v-if="item.state !== AgendaItemState.Pending">
									· {{ $t("board.live.turnout", { n: item.ballots.total, total: live.meeting.codesIssued }) }}</span
								>
							</div>
							<template #append>
								<v-btn
									v-if="!archived && !smAndDown"
									icon="mdi-link-variant"
									variant="text"
									size="small"
									class="me-1 text-medium-emphasis"
									:aria-label="$t('board.item.copyScreenLink')"
									:title="$t('board.item.copyScreenLink')"
									@click="copyScreenLink(item)" />
								<v-btn
									v-if="!archived && item.id === nextItem?.id && openItem"
									variant="outlined"
									color="primary"
									:loading="busy === item.id"
									@click="toggle(item.id, true)"
									>{{ $t("board.live.openNext") }}</v-btn
								>
								<v-btn
									v-else-if="!archived && item.state === AgendaItemState.Pending && item.id !== nextItem?.id"
									variant="text"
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
					</v-list>
				</v-card>
			</v-col>

			<!-- Third level: tools the board needs now and then, in a quiet side column. -->
			<v-col cols="12" md="4">
				<v-card class="pa-6 mb-4">
					<h2 class="text-title-medium font-weight-bold">{{ $t("board.live.screenTitle") }}</h2>
					<p class="text-body-medium text-medium-emphasis mt-1">{{ $t("board.live.qrHelp") }}</p>
					<div class="d-flex align-center ga-4 mt-4">
						<qr-code :value="origin" :size="104" />
						<span class="text-body-medium font-weight-bold text-break">{{ host }}</span>
					</div>
					<v-btn
						variant="text"
						color="primary"
						class="px-0 mt-2"
						append-icon="mdi-open-in-new"
						:href="hallUrl"
						target="_blank"
						>{{ $t("board.live.openScreen") }}</v-btn
					>
				</v-card>
				<v-card class="pa-6 mb-4">
					<v-skeleton-loader v-if="!voterList" type="list-item-two-line@2" />
					<check-in-panel
						v-else
						:meeting="live.meeting"
						:items="live.items"
						:list="voterList"
						@checked-in="checkedIn"
						@changed="voters.load()" />
				</v-card>
				<v-card class="pa-6">
					<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.live.turnoutTitle") }}</h2>
					<div class="voxa-kpis">
						<div v-for="kpi in kpis" :key="kpi.label">
							<div class="text-title-large font-weight-bold">{{ kpi.value }}</div>
							<div class="text-body-small text-medium-emphasis">{{ kpi.label }}</div>
						</div>
					</div>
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
 * A member signed in at the door. Only that member (and those they vote for by proxy) changes, so the list is updated in place; the meeting is loaded
 * again only when this first code makes it ready to open items.
 */
function checkedIn(result: CheckInResultModel): void {
	// The members this one votes for by proxy got their code too.
	if (voters.data.value)
		voters.data.value = [result.voter, ...result.proxies.map((p) => p.voter)].reduce(withVoter, voters.data.value)
	if ((result.codeIssued || result.proxies.length > 0) && live.value?.meeting.status !== MeetingStatus.Ready)
		void load()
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
const nextItem = computed(() => live.value?.items.find((i) => i.state === AgendaItemState.Pending))

/** The item at the top of the screen: the open one, else the next one to open once members have codes. */
const focus = computed(() => {
	if (openItem.value) return { item: openItem.value, open: true }
	if (nextItem.value && live.value?.meeting.status === MeetingStatus.Ready) return { item: nextItem.value, open: false }
	return null
})

/** On a phone the one thing the chair does next: close the open item, else open the next one. */
const phoneAction = computed(() => {
	if (archived.value || live.value?.meeting.status !== MeetingStatus.Ready) return null
	if (openItem.value)
		return { item: openItem.value, open: false, label: t("board.live.closeItem", { n: openItem.value.position }) }
	const next = nextItem.value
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
	.voxa-live__count {
		font-size: 3rem;
		line-height: 1;
		font-variant-numeric: tabular-nums;
	}

	.voxa-live-item__n {
		display: inline-block;
		width: 2rem;
	}

	.voxa-live-item--current {
		background: rgba(var(--v-theme-primary), 0.06);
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
