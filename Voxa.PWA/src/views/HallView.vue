<template>
	<v-main class="bg-primary">
		<div class="voxa-stage">
			<header class="d-flex align-center voxa-stage__top">
				<div class="bg-surface rounded-lg voxa-stage__logo"><club-logo height="100%" /></div>
				<div class="voxa-stage__meeting">
					<div class="font-weight-bold">{{ club.brand.clubName }}</div>
					<div style="opacity: 0.8">{{ screen?.meetingName }}</div>
				</div>
				<v-spacer />
				<div v-if="screen?.openItem" class="voxa-stage__pill">
					<span class="voxa-live-dot" aria-hidden="true" />{{ $t("hall.votingOpen") }}
				</div>
			</header>

			<v-skeleton-loader v-if="!screen && !failed" type="heading, paragraph" bg-color="transparent" />
			<p v-else-if="failed" class="voxa-heading voxa-stage__title">{{ $t("hall.unavailable") }}</p>

			<!-- A result the board put on screen. -->
			<div v-else-if="screen?.result && !screen.openItem" class="voxa-stage__main voxa-stage__main--result">
				<div>
					<p class="voxa-eyebrow text-accent mb-2 voxa-stage__eyebrow">
						{{ $t("hall.result", { n: screen.result.position }) }}
					</p>
					<h1 class="voxa-heading voxa-stage__title mb-6">{{ screen.result.title }}</h1>
					<div class="voxa-stage__verdict" :class="{ 'voxa-stage__verdict--muted': !decided }">
						<v-icon :icon="verdictIcon" />
						{{ $t(`board.result.outcome.${screen.result.outcome}`) }}
					</div>
					<p class="mt-6 voxa-stage__meta">
						<template v-if="screen.result.kind === AgendaItemKind.Proposal"
							>{{ $t("board.item.majority") }}: {{ $t(`board.item.majority${screen.result.majority}`) }} ·
						</template>
						{{ $t("hall.counted", { n: screen.result.ballots.total }) }}
					</p>
				</div>
				<result-bars :result="screen.result" large stage />
			</div>

			<!-- The open item, or the invitation to vote, with the QR code. -->
			<div v-else class="voxa-stage__main">
				<div>
					<template v-if="screen?.openItem">
						<p class="voxa-eyebrow text-accent mb-2 voxa-stage__eyebrow">
							{{ $t("hall.open", { n: screen.openItem.position }) }}
						</p>
						<h1 class="voxa-heading voxa-stage__title mb-6">{{ screen.openItem.title }}</h1>
						<div class="d-flex align-baseline flex-wrap voxa-stage__count">
							<span class="voxa-heading">{{ screen.openItem.ballots.total }}</span>
							<span>{{ $t("hall.votesReceived", screen.openItem.ballots.total) }}</span>
						</div>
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
import { AgendaItemKind, ResultOutcome, type ScreenModel } from "@/logic/api"
import { useApi } from "@/services/useApi"
import { usePolling } from "@/services/usePolling"
import { useClubStore } from "@/store/ClubStore"

const props = defineProps<{ meetingId: string }>()
const api = useApi()
const club = useClubStore()
const screen = ref<ScreenModel | null>(null)
const failed = ref(false)
const origin = window.location.origin
const host = window.location.host

/** Adopted, rejected and elected are decisions; the others (tie, no majority, no votes) are shown muted. */
const decided = computed(() =>
	[ResultOutcome.Adopted, ResultOutcome.Rejected, ResultOutcome.Elected].includes(
		screen.value?.result?.outcome ?? ResultOutcome.NoVotes
	)
)
const verdictIcon = computed(() => {
	const outcome = screen.value?.result?.outcome
	if (outcome === ResultOutcome.Rejected) return "mdi-close-circle-outline"
	if (outcome === ResultOutcome.Adopted || outcome === ResultOutcome.Elected) return "mdi-check-circle-outline"
	return "mdi-scale-balance"
})

usePolling(async () => {
	try {
		screen.value = (await api.screen.screenDetail(props.meetingId)).data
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
		border-radius: 999px;
		background: rgba(var(--v-theme-on-primary), 0.12);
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
		grid-template-columns: minmax(0, 1fr) minmax(0, 1.5fr);
	}

	.voxa-stage__eyebrow {
		font-size: 0.9em;
	}

	.voxa-stage__title {
		font-size: clamp(2rem, 5.5vw, 7rem);
		line-height: 1;
	}

	.voxa-stage__count {
		gap: 0.6em;
		margin-bottom: 2.5vw;
		font-size: 1.4em;
	}

	.voxa-stage__count .voxa-heading {
		font-size: clamp(3rem, 8vw, 10rem);
		line-height: 1;
		font-variant-numeric: tabular-nums;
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
		padding: 2vw;
		border-radius: 2vw;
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
