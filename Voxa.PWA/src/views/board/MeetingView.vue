<template>
	<v-skeleton-loader v-if="loader.loading.value && !meeting" type="heading, card, card" />
	<v-alert v-else-if="loader.error.value && !meeting" type="error" variant="tonal">{{
		$t(loader.error.value.messageKey)
	}}</v-alert>
	<template v-else-if="meeting">
		<meeting-phases :meeting="meeting" phase="prep" :progress="progressText">
			<template #action>
				<v-btn color="primary" size="large" v-bind="nextAction.bind" @click="nextAction.run">{{
					nextAction.label
				}}</v-btn>
			</template>
		</meeting-phases>

		<v-card>
			<!-- 1. The meeting itself, with its advance voting window. -->
			<prep-step
				:number="1"
				:title="$t('board.meeting.section')"
				:summary="meetingSummary"
				:state="state('meeting')"
				:open="openStep === 'meeting'"
				@update:open="toggle('meeting', $event)">
				<p class="mb-1">
					{{ formatDateTime(meeting.startsAt) }}<span v-if="meeting.location"> · {{ meeting.location }}</span>
				</p>
				<p class="text-body-medium text-medium-emphasis mb-3">{{ $t(`board.meeting.kind${meeting.kind}`) }}</p>
				<p v-if="meeting.advanceVoting && meeting.advanceOpensAt" class="mb-1">
					{{
						$t("board.meeting.advanceWindow", {
							from: formatDateTime(meeting.advanceOpensAt),
							to: formatDateTime(meeting.startsAt),
						})
					}}
				</p>
				<p v-else class="mb-1">{{ $t("board.meeting.noAdvance") }}</p>
				<p class="text-body-medium text-medium-emphasis mb-4">
					{{ $t("board.meeting.earliest", { date: formatDate(meeting.earliestAdvanceOpensAt) }) }}
				</p>
				<div class="d-flex flex-wrap ga-2">
					<v-btn variant="tonal" color="primary" prepend-icon="mdi-pencil" @click="meetingDialog = true">{{
						$t("common.edit")
					}}</v-btn>
					<v-btn
						v-if="meeting.status === MeetingStatus.Draft"
						variant="text"
						color="error"
						@click="confirmDelete = true"
						>{{ $t("board.meeting.delete") }}</v-btn
					>
				</div>
			</prep-step>

			<!-- 2. The agenda. -->
			<prep-step
				:number="2"
				:title="$t('board.item.section')"
				:summary="$t('board.steps.itemsSummary', meeting.items.length)"
				:state="state('items')"
				:open="openStep === 'items'"
				@update:open="toggle('items', $event)">
				<ol v-if="meeting.items.length" class="voxa-agenda mb-3">
					<li v-for="(item, index) in meeting.items" :key="item.id" class="voxa-agenda__item">
						<span class="voxa-agenda__number" aria-hidden="true">{{ item.position }}</span>
						<span class="voxa-agenda__text">
							<span class="font-weight-bold">{{ item.title }}</span>
							<span class="text-body-medium text-medium-emphasis">
								{{ itemDetail(item) }}<span v-if="!item.advanceVoting"> · {{ $t("board.item.hallOnly") }}</span>
							</span>
						</span>
						<v-menu location="bottom end">
							<template #activator="{ props: menu }">
								<v-btn
									v-bind="menu"
									icon="mdi-dots-vertical"
									variant="text"
									:aria-label="$t('board.item.actions', { title: item.title })" />
							</template>
							<v-list>
								<v-list-item
									prepend-icon="mdi-pencil-outline"
									:title="$t('common.edit')"
									:disabled="item.locked"
									@click="openItem(item)" />
								<v-list-item
									prepend-icon="mdi-arrow-up"
									:title="$t('board.item.up')"
									:disabled="index === 0"
									@click="move(index, -1)" />
								<v-list-item
									prepend-icon="mdi-arrow-down"
									:title="$t('board.item.down')"
									:disabled="index === meeting.items.length - 1"
									@click="move(index, 1)" />
								<v-list-item
									prepend-icon="mdi-link-variant"
									:title="$t('board.item.copyScreenLink')"
									@click="copyScreenLink(item)" />
								<v-divider />
								<v-list-item
									prepend-icon="mdi-delete-outline"
									:title="$t('common.delete')"
									:disabled="item.locked"
									base-color="error"
									@click="removeItem(item)" />
							</v-list>
						</v-menu>
					</li>
				</ol>
				<v-btn variant="tonal" color="primary" prepend-icon="mdi-plus" class="mb-3" @click="openItem(null)">{{
					$t("board.item.add")
				}}</v-btn>
				<p class="text-body-medium text-medium-emphasis">{{ $t("board.item.lockNote") }}</p>
			</prep-step>

			<!-- 3. Who may vote. -->
			<prep-step
				:number="3"
				:title="$t('board.voters.section')"
				:summary="membersSummary"
				:state="state('members')"
				:open="openStep === 'members'"
				@update:open="toggle('members', $event)">
				<v-skeleton-loader v-if="!list" type="list-item-two-line@3" />
				<members-panel v-else :meeting="meeting" :list="list" @changed="reloadAll" />
			</prep-step>

			<!-- 4. How members get their code: one route, and only that route's controls. -->
			<prep-step
				:number="4"
				:title="$t('board.steps.codes')"
				:summary="codesSummary"
				:state="state('codes')"
				:open="openStep === 'codes'"
				@update:open="toggle('codes', $event)">
				<div role="radiogroup" :aria-label="$t('board.steps.codes')" class="voxa-routes mb-4">
					<button
						type="button"
						role="radio"
						class="voxa-choice"
						:aria-checked="route === 'mail'"
						@click="choose('mail')">
						<v-icon :icon="route === 'mail' ? 'mdi-radiobox-marked' : 'mdi-radiobox-blank'" color="primary" />
						<span class="d-flex flex-column">
							<span class="font-weight-bold">{{ $t("board.steps.routeMail") }}</span>
							<span class="text-body-medium">{{ $t("board.steps.routeMailText") }}</span>
						</span>
					</button>
					<button
						type="button"
						role="radio"
						class="voxa-choice"
						:aria-checked="route === 'door'"
						@click="choose('door')">
						<v-icon :icon="route === 'door' ? 'mdi-radiobox-marked' : 'mdi-radiobox-blank'" color="primary" />
						<span class="d-flex flex-column">
							<span class="font-weight-bold">{{ $t("board.steps.routeDoor") }}</span>
							<span class="text-body-medium">{{ $t("board.steps.routeDoorText") }}</span>
						</span>
					</button>
				</div>
				<template v-if="route === 'mail'">
					<v-skeleton-loader v-if="!list" type="paragraph" />
					<p v-else-if="!list.total" class="text-body-medium">{{ $t("board.steps.membersFirst") }}</p>
					<codes-panel v-else :meeting="meeting" :list="list" @changed="reloadAll" />
				</template>
				<template v-else-if="route === 'door'">
					<v-alert v-if="meeting.advanceVoting" type="warning" variant="tonal" class="mb-3">{{
						$t("board.steps.doorAdvance")
					}}</v-alert>
					<p class="mb-3">{{ $t("board.steps.doorReady") }}</p>
					<v-btn variant="tonal" color="primary" :to="{ name: 'live', params: { id: meeting.id } }">{{
						$t("board.phase.toLive")
					}}</v-btn>
				</template>
			</prep-step>
		</v-card>

		<board-action-bar>
			<v-btn color="primary" size="x-large" block v-bind="nextAction.bind" @click="nextAction.run">{{
				nextAction.label
			}}</v-btn>
		</board-action-bar>

		<MeetingDialog v-model="meetingDialog" :meeting="meeting" @saved="onMeetingSaved" />
		<ItemDialog v-model="itemDialog" :meeting-id="meeting.id" :item="editing" @saved="onItemSaved" />
		<confirm-dialog
			v-model="confirmDelete"
			:title="$t('board.meeting.delete')"
			:text="$t('board.meeting.deleteConfirm')"
			:confirm="$t('board.meeting.delete')"
			@confirm="remove" />
		<v-snackbar v-model="snackbar" timeout="4000">{{ snackbarText }}</v-snackbar>
	</template>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter, type RouteLocationRaw } from "vue-router"
import BoardActionBar from "@/components/BoardActionBar.vue"
import CodesPanel from "@/components/CodesPanel.vue"
import ConfirmDialog from "@/components/ConfirmDialog.vue"
import ItemDialog from "@/components/ItemDialog.vue"
import MeetingDialog from "@/components/MeetingDialog.vue"
import MeetingPhases from "@/components/MeetingPhases.vue"
import MembersPanel from "@/components/MembersPanel.vue"
import PrepStep from "@/components/PrepStep.vue"
import {
	AgendaItemKind,
	MailDelivery,
	MajorityRule,
	MeetingStatus,
	OptionRole,
	type AgendaItemModel,
} from "@/logic/api"
import { normalizeApiError } from "@/logic/ApiError"
import { formatDate, formatDateTime } from "@/services/format"
import { copyText, hallItemUrl } from "@/services/hallLink"
import {
	chosenRoute,
	loadRoute,
	prepSteps,
	saveRoute,
	type CodeRoute,
	type PrepStepKey,
	type StepState,
} from "@/services/meetingSteps"
import { useApi } from "@/services/useApi"
import { useLoader } from "@/services/useLoader"

const props = defineProps<{ id: string }>()
const api = useApi()
const router = useRouter()
const { t } = useI18n()
const loader = useLoader(async () => (await api.admin.adminMeetingsDetail(props.id)).data)
const voters = useLoader(async () => (await api.admin.adminMeetingsVotersList(props.id)).data)
const meeting = computed(() => loader.data.value)
const list = computed(() => voters.data.value)
const meetingDialog = ref(false)
const itemDialog = ref(false)
const editing = ref<AgendaItemModel | null>(null)
const confirmDelete = ref(false)
const snackbar = ref(false)
const snackbarText = ref("")
const storedRoute = ref<string | null>(loadRoute(props.id))
const openStep = ref<PrepStepKey | null>(null)

onMounted(async () => {
	await Promise.all([loader.load(), voters.load()])
	// An archived meeting has nothing left to prepare: show its results.
	if (meeting.value?.status === MeetingStatus.Archived)
		await router.replace({ name: "after", params: { id: props.id } })
})

const route = computed<CodeRoute | null>(() =>
	chosenRoute(storedRoute.value, { codesSent: list.value?.codesSent ?? 0, checkedIn: list.value?.checkedIn ?? 0 })
)
const pendingMail = computed(() => list.value?.voters.filter((v) => !v.codeSent && v.email).length ?? 0)
const steps = computed(() =>
	prepSteps({
		itemCount: meeting.value?.items.length ?? 0,
		voterCount: list.value?.total ?? meeting.value?.voterCount ?? 0,
		pendingMail: pendingMail.value,
		codesSent: list.value?.codesSent ?? 0,
		route: route.value,
	})
)
const nextStep = computed(() => steps.value.find((s) => s.state === "next")?.key ?? null)
const progressText = computed(() =>
	t("board.phase.progress", { done: steps.value.filter((s) => s.state === "done").length, total: steps.value.length })
)

// The next step starts open, once the data is there; after that the board opens and closes steps.
watch(
	() => !!meeting.value && !!list.value,
	(ready) => {
		if (ready && openStep.value === null) openStep.value = nextStep.value
	},
	{ immediate: true }
)

function state(key: PrepStepKey): StepState {
	return steps.value.find((s) => s.key === key)?.state ?? "todo"
}

function toggle(key: PrepStepKey, open: boolean): void {
	openStep.value = open ? key : null
}

/** Opens a step and brings it into view, for the next-step button. */
async function show(key: PrepStepKey): Promise<void> {
	openStep.value = key
	await nextTick()
	document.querySelectorAll(".voxa-step")[["meeting", "items", "members", "codes"].indexOf(key)]?.scrollIntoView({
		behavior: "smooth",
		block: "start",
	})
}

function choose(value: CodeRoute): void {
	storedRoute.value = value
	saveRoute(props.id, value)
}

/** The one main action of the page: the next step, or the meeting day once everything is prepared. */
const nextAction = computed<{ label: string; run: () => void; bind: { to?: RouteLocationRaw } }>(() => {
	switch (nextStep.value) {
		case "items":
			return { label: t("board.steps.next.items"), run: (): void => openItem(null), bind: {} }
		case "members":
			return { label: t("board.steps.next.members"), run: (): void => void show("members"), bind: {} }
		case "codes":
			return route.value === "mail"
				? { label: t("board.steps.next.send", { n: pendingMail.value }), run: (): void => void show("codes"), bind: {} }
				: { label: t("board.steps.next.codes"), run: (): void => void show("codes"), bind: {} }
		default:
			return {
				label: t("board.phase.toLive"),
				run: (): void => {},
				bind: { to: { name: "live", params: { id: props.id } } },
			}
	}
})

const meetingSummary = computed(() => {
	const m = meeting.value
	if (!m) return ""
	const when = formatDateTime(m.startsAt) + (m.location ? ` · ${m.location}` : "")
	const advance =
		m.advanceVoting && m.advanceOpensAt
			? t("board.steps.advanceFrom", { date: formatDate(m.advanceOpensAt) })
			: t("board.steps.noAdvance")
	return `${when} · ${advance}`
})

const membersSummary = computed(() => {
	const l = list.value
	if (!l) return ""
	if (!l.total) return t("board.steps.membersNone")
	return t("board.steps.membersSummary", { total: l.total, guardian: l.viaGuardian, noEmail: l.withoutEmail })
})

const codesSummary = computed(() => {
	const l = list.value
	if (route.value === "door") return t("board.steps.codesDoor")
	if (route.value !== "mail" || !l) return t("board.steps.codesUndecided")
	if (!l.codesSent) return t("board.steps.codesMailNotSent")
	let text = t("board.steps.codesMailSent", { sent: l.codesSent })
	if (l.deliveryTracking) {
		const delivered = l.voters.filter((v) => v.mailDelivery === MailDelivery.Delivered).length
		text += t("board.steps.codesDelivered", { n: delivered })
	}
	if (l.undelivered) text += t("board.steps.codesFailed", { n: l.undelivered })
	return text
})

function notify(text: string): void {
	snackbarText.value = text
	snackbar.value = true
}

async function reloadAll(): Promise<void> {
	await Promise.all([loader.load(), voters.load()])
}

async function copyScreenLink(item: AgendaItemModel): Promise<void> {
	const url = hallItemUrl(props.id, item.id)
	notify(
		(await copyText(url))
			? t("board.item.screenLinkCopied", { n: item.position })
			: t("board.item.screenLinkFailed", { url })
	)
}

function itemDetail(item: AgendaItemModel): string {
	if (item.kind === AgendaItemKind.Proposal) {
		return `${t("board.item.proposal")} · ${item.majority === MajorityRule.TwoThirds ? t("board.item.majorityTwoThirds") : t("board.item.majorityAbsolute")}`
	}
	const candidates = item.options.filter((o) => o.role === OptionRole.Candidate).length
	return `${t("board.item.election")} · ${t("board.item.seatsCandidates", { seats: item.seats, candidates })}`
}

function openItem(item: AgendaItemModel | null): void {
	editing.value = item
	itemDialog.value = true
}

async function onMeetingSaved(): Promise<void> {
	meetingDialog.value = false
	notify(t("common.saved"))
	await loader.load()
}

async function onItemSaved(): Promise<void> {
	itemDialog.value = false
	notify(t("common.saved"))
	await loader.load()
}

async function run(action: () => Promise<unknown>, done?: string): Promise<boolean> {
	try {
		await action()
		if (done) notify(done)
		return true
	} catch (error) {
		const normalized = normalizeApiError(error)
		notify(normalized.problem?.detail ?? t(normalized.messageKey))
		return false
	}
}

async function move(index: number, delta: number): Promise<void> {
	if (!meeting.value) return
	const ids = meeting.value.items.map((i) => i.id)
	const [moved] = ids.splice(index, 1)
	if (moved === undefined) return
	ids.splice(index + delta, 0, moved)
	const id = meeting.value.id
	if (await run(() => api.admin.adminMeetingsItemsOrderUpdate(id, { itemIds: ids }))) await loader.load()
}

async function removeItem(item: AgendaItemModel): Promise<void> {
	if (await run(() => api.admin.adminItemsDelete(item.id), t("common.deleted"))) await loader.load()
}

async function remove(): Promise<void> {
	if (!meeting.value) return
	const id = meeting.value.id
	if (await run(() => api.admin.adminMeetingsDelete(id))) await router.replace({ name: "meetings" })
}
</script>

<style>
@layer app {
	.voxa-agenda {
		display: flex;
		flex-direction: column;
		gap: 8px;
		margin: 0;
		padding: 0;
		list-style: none;
	}

	.voxa-agenda__item {
		display: flex;
		align-items: center;
		gap: 12px;
		padding: 8px 4px 8px 12px;
		border: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
		border-radius: 12px;
	}

	.voxa-agenda__number {
		width: 1.5em;
		flex-shrink: 0;
		color: rgba(var(--v-theme-on-surface), var(--v-medium-emphasis-opacity));
		font-weight: 600;
	}

	.voxa-agenda__text {
		display: flex;
		flex: 1;
		flex-direction: column;
		min-width: 0;
	}

	.voxa-routes {
		display: grid;
		grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
		gap: 12px;
	}
}
</style>
