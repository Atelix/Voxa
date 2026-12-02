<template>
	<v-main class="bg-primary">
		<div class="voxa-braid voxa-stage__braid" aria-hidden="true" />
		<div class="voxa-stage">
			<header class="d-flex align-center voxa-stage__top">
				<div class="voxa-patch voxa-stage__logo"><club-logo height="100%" /></div>
				<div class="voxa-stage__meeting">
					<div class="font-weight-bold">{{ club.brand.clubName }}</div>
					<div style="opacity: 0.8">{{ screen?.meetingName }}</div>
				</div>
				<v-spacer />
				<div v-if="openItem" class="voxa-stage__pill">
					<span class="voxa-live-dot" aria-hidden="true" />{{ $t("hall.votingOpen") }}
				</div>
			</header>

			<v-skeleton-loader v-if="!screen && !failed" type="heading, paragraph" bg-color="transparent" />
			<p v-else-if="failed" class="voxa-heading voxa-stage__title">{{ $t("hall.unavailable") }}</p>

			<!-- A result the board put on screen. -->
			<div v-else-if="result && !openItem" class="voxa-stage__main voxa-stage__main--result">
				<div>
					<div class="voxa-numbered voxa-stage__head mb-6">
						<span class="voxa-jersey voxa-jersey--on-primary voxa-stage__number" aria-hidden="true">{{
							result.position
						}}</span>
						<h1 class="voxa-heading voxa-stage__title">
							<span class="d-sr-only">{{ $t("hall.result", { n: result.position }) }}: </span>{{ result.title }}
						</h1>
					</div>
					<div class="voxa-stage__verdict" :class="{ 'voxa-stage__verdict--muted': !decided }">
						<v-icon :icon="verdictIcon" />
						{{ $t(`board.result.outcome.${result.outcome}`) }}
					</div>
					<p class="mt-6 voxa-stage__meta">
						<template v-if="result.kind === AgendaItemKind.Proposal"
							>{{ $t("board.item.majority") }}: {{ $t(`board.item.majority${result.majority}`) }} ·
						</template>
						{{ $t("hall.counted", { n: result.ballots.total }) }}
					</p>
				</div>
				<result-bars :result="result" large stage />
			</div>

			<!-- An item's own screen once voting has closed, until the board shows the result. -->
			<div v-else-if="screen?.item?.state === AgendaItemState.Closed" class="voxa-stage__main voxa-stage__main--single">
				<div>
					<div class="voxa-numbered voxa-stage__head mb-6">
						<span class="voxa-jersey voxa-jersey--on-primary voxa-stage__number" aria-hidden="true">{{
							screen.item.position
						}}</span>
						<h1 class="voxa-heading voxa-stage__title">
							<span class="d-sr-only">{{ $t("hall.item", { n: screen.item.position }) }}: </span>{{ screen.item.title }}
						</h1>
					</div>
					<div class="voxa-stage__verdict voxa-stage__verdict--muted">
						<v-icon icon="mdi-lock-outline" />
						{{ $t("hall.closed") }}
					</div>
					<p class="mt-6 voxa-stage__meta">{{ $t("hall.resultFollows") }}</p>
				</div>
			</div>

			<!-- The open item, or the invitation to vote, with the QR code. -->
			<div v-else class="voxa-stage__main">
				<div>
					<template v-if="openItem">
						<div class="voxa-numbered voxa-stage__head mb-8">
							<span class="voxa-jersey voxa-jersey--on-primary voxa-stage__number" aria-hidden="true">{{
								openItem.position
							}}</span>
							<h1 class="voxa-heading voxa-stage__title">
								<span class="d-sr-only">{{ $t("hall.open", { n: openItem.position }) }}: </span>{{ openItem.title }}
							</h1>
						</div>
						<div class="d-flex align-baseline flex-wrap voxa-stage__count">
							<span class="voxa-jersey-plain text-accent">{{ openItem.ballots.total }}</span>
							<span>{{ $t("hall.votesReceived", openItem.ballots.total) }}</span>
						</div>
					</template>
					<!-- An item's own screen before voting opens: the item, and how to vote once it does. -->
					<template v-else-if="screen?.item">
						<div class="voxa-numbered voxa-stage__head mb-4">
							<span class="voxa-jersey voxa-jersey--on-primary voxa-stage__number" aria-hidden="true">{{
								screen.item.position
							}}</span>
							<h1 class="voxa-heading voxa-stage__title">
								<span class="d-sr-only">{{ $t("hall.item", { n: screen.item.position }) }}: </span
								>{{ screen.item.title }}
							</h1>
						</div>
						<p class="voxa-stage__meta mb-8">{{ $t("hall.opensSoon") }}</p>
					</template>
					<h1 v-else class="voxa-heading voxa-stage__title mb-8">{{ $t("hall.waiting") }}</h1>
					<ol class="d-flex flex-column voxa-stage__steps">
						<li v-for="n in 3" :key="n" class="d-flex align-center">
							<span
								class="bg-accent rounded-circle d-flex align-center justify-center flex-shrink-0 font-weight-bold"
								>{{ n }}</span
							>
							{{ $t(`hall.step${n}`) }}
						</li>
					</ol>
					<p class="voxa-stage__meta mt-6">{{ $t("hall.noPhone") }}</p>
				</div>
				<div class="voxa-stage__qr bg-surface">
					<qr-code :value="origin" :size="480" />
					<p class="voxa-heading">{{ host }}</p>
				</div>
			</div>
		</div>
	</v-main>
</template>

<script setup lang="ts">
import { computed, ref } from "vue"
import ClubLogo from "@/components/ClubLogo.vue"
import QrCode from "@/components/QrCode.vue"
import ResultBars from "@/components/ResultBars.vue"
import {
	AgendaItemKind,
	AgendaItemState,
	ResultOutcome,
	type LiveItemModel,
	type ResultModel,
	type ScreenItemModel,
	type ScreenModel,
} from "@/logic/api"
import { useApi } from "@/services/useApi"
import { usePolling } from "@/services/usePolling"
import { useClubStore } from "@/store/ClubStore"

/** What the stage shows: the meeting's hall screen, or the screen of one item (`item` is set) for its slide. */
interface Stage {
	meetingName: string
	openItem: LiveItemModel | null
	result: ResultModel | null
	item: Pick<ScreenItemModel, "position" | "title" | "state"> | null
}

/** Without `itemId` the screen follows the board; with it, the screen stays on that one item. */
const props = defineProps<{ meetingId: string; itemId?: string }>()
const api = useApi()
const club = useClubStore()
const screen = ref<Stage | null>(null)
const failed = ref(false)
const origin = window.location.origin
const host = window.location.host

const openItem = computed(() => screen.value?.openItem ?? null)
const result = computed(() => screen.value?.result ?? null)

/** Adopted, rejected and elected are decisions; the others (tie, no majority, no votes) are shown muted. */
const decided = computed(() =>
	[ResultOutcome.Adopted, ResultOutcome.Rejected, ResultOutcome.Elected].includes(
		result.value?.outcome ?? ResultOutcome.NoVotes
	)
)
const verdictIcon = computed(() => {
	const outcome = result.value?.outcome
	if (outcome === ResultOutcome.Rejected) return "mdi-close-circle-outline"
	if (outcome === ResultOutcome.Adopted || outcome === ResultOutcome.Elected) return "mdi-check-circle-outline"
	return "mdi-scale-balance"
})

function fromMeeting(model: ScreenModel): Stage {
	return { meetingName: model.meetingName, openItem: model.openItem ?? null, result: model.result ?? null, item: null }
}

function fromItem(model: ScreenItemModel): Stage {
	return {
		meetingName: model.meetingName,
		openItem: model.openItem ?? null,
		result: model.result ?? null,
		item: { position: model.position, title: model.title, state: model.state },
	}
}

usePolling(async () => {
	try {
		screen.value = props.itemId
			? fromItem((await api.screen.screenItemsDetail(props.meetingId, props.itemId)).data)
			: fromMeeting((await api.screen.screenDetail(props.meetingId)).data)
		failed.value = false
	} catch {
		failed.value = !screen.value
	}
}, 3000)
</script>

<style>
@layer app {
	/* The hall screen is sized to the screen width, so it fills a projector or a TV the same way. */
	.voxa-stage {
		display: flex;
		flex-direction: column;
		gap: 3vw;
		min-height: 100vh;
		padding: 3.5vw 5vw;
		font-size: clamp(1rem, 1.6vw, 2rem);
	}

	.voxa-stage__top {
		gap: 1.5vw;
	}

	.voxa-stage__logo {
		height: clamp(44px, 4.5vw, 96px);
		padding: 0.5vw 0.9vw;
	}

	.voxa-stage__pill {
		display: inline-flex;
		align-items: center;
		padding: 0.4em 1em;
		border: 0.15em solid rgb(var(--v-theme-accent));
		border-radius: 999px;
		font-weight: 600;
	}

	.voxa-stage__main {
		display: grid;
		flex: 1;
		grid-template-columns: minmax(0, 1.5fr) minmax(0, 1fr);
		gap: 5vw;
		align-items: center;
	}

	.voxa-stage__main--result {
		grid-template-columns: minmax(0, 1.1fr) minmax(0, 1fr);
	}

	.voxa-stage__main--result .voxa-stage__number {
		font-size: clamp(3rem, 9vw, 11rem);
	}

	.voxa-stage__main--result .voxa-stage__title {
		font-size: clamp(2rem, 4.5vw, 5.5rem);
	}

	.voxa-stage__main--single {
		grid-template-columns: minmax(0, 1fr);
	}

	.voxa-stage__braid {
		height: 1.8vw;
		min-height: 14px;
	}

	.voxa-stage__head {
		gap: 2.5vw;
	}

	.voxa-stage__number {
		font-size: clamp(4rem, 13vw, 16rem);
	}

	.voxa-stage__title {
		font-size: clamp(2rem, 5.5vw, 7rem);
		line-height: 1;
		/* A long word such as "Statutenwijziging" breaks instead of running into the result bars. */
		overflow-wrap: break-word;
		hyphens: auto;
	}

	.voxa-stage__count {
		gap: 0.6em;
		margin-bottom: 2.5vw;
		font-size: 1.4em;
	}

	.voxa-stage__count .voxa-jersey-plain {
		font-size: clamp(3rem, 8vw, 10rem);
	}

	.voxa-stage__steps {
		gap: 1.2vw;
		padding: 0;
		list-style: none;
	}

	.voxa-stage__steps li {
		gap: 1em;
	}

	.voxa-stage__steps span {
		width: 2em;
		height: 2em;
		color: rgb(var(--v-theme-primary));
	}

	.voxa-stage__meta {
		opacity: 0.8;
		font-size: 0.9em;
	}

	.voxa-stage__qr {
		display: grid;
		justify-items: center;
		gap: 1vw;
		justify-self: end;
		width: min(100%, 32vw);
		padding: 2.2vw;
		border-radius: 2vw;
		/* The QR code as a stitched patch: a dashed seam inside the white edge. */
		outline: 0.3vw dashed rgb(var(--v-theme-accent));
		outline-offset: -1.1vw;
	}

	.voxa-stage__qr img {
		width: 100%;
		height: auto;
	}

	.voxa-stage__qr p {
		font-size: 1.3em;
	}

	.voxa-stage__verdict {
		display: inline-flex;
		align-items: center;
		gap: 0.4em;
		padding: 0.3em 0.9em;
		border-radius: 999px;
		background: rgb(var(--v-theme-accent));
		color: rgb(var(--v-theme-on-accent));
		font-family: var(--voxa-heading-font, "Montserrat"), system-ui, sans-serif;
		font-size: 1.8em;
		font-weight: 600;
	}

	.voxa-stage__verdict--muted {
		background: rgba(var(--v-theme-on-primary), 0.15);
		color: rgb(var(--v-theme-on-primary));
	}

	/* A phone or a portrait screen: stack the columns. */
	@media (max-width: 760px) {
		.voxa-stage__main,
		.voxa-stage__main--result {
			grid-template-columns: minmax(0, 1fr);
		}

		.voxa-stage__qr {
			justify-self: center;
			width: min(100%, 320px);
		}
	}
}
</style>
