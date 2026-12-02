<template>
	<div class="px-4 pt-4">
		<v-btn variant="text" prepend-icon="mdi-arrow-left" class="mb-2 px-0" :to="{ name: 'items' }">{{
			$t("vote.allItems")
		}}</v-btn>

		<v-skeleton-loader v-if="!session" type="heading, paragraph, list-item@3" />

		<v-card v-else-if="!item" class="pa-6 text-center">{{ $t("vote.notFound") }}</v-card>

		<!-- Done: the vote was stored. -->
		<v-card v-else-if="step === 'done'" class="pa-6 text-center">
			<v-avatar color="primary-container" size="88" class="mb-4">
				<v-icon icon="mdi-check-bold" size="48" />
			</v-avatar>
			<h1 class="voxa-heading text-primary text-headline-small mb-2">{{ $t("vote.receivedTitle") }}</h1>
			<p class="text-title-medium mb-3">{{ item.title }}</p>
			<p v-if="counted > 1" class="text-body-medium mb-2">{{ $t("vote.receivedFor", { n: counted }) }}</p>
			<p class="text-body-medium text-medium-emphasis mb-6">{{ $t("vote.receivedResult") }}</p>
			<v-btn v-if="available.length" color="primary" size="large" block class="mb-2" @click="again">{{
				$t("vote.voteOthers", available.length)
			}}</v-btn>
			<v-btn
				color="primary"
				:variant="available.length ? 'tonal' : 'flat'"
				size="large"
				block
				:to="{ name: 'items' }"
				>{{ $t("vote.backToItems") }}</v-btn
			>
		</v-card>

		<!-- This code already voted here. -->
		<v-card v-else-if="item.status === BallotItemStatus.Voted || conflict" class="pa-6">
			<h1 class="voxa-heading text-primary mb-2" style="font-size: 1.4rem">{{ $t("vote.alreadyTitle") }}</h1>
			<p class="mb-4">
				{{ $t(voter.codes.length > 1 ? "vote.alreadyTextSeveral" : "vote.alreadyText", { title: item.title }) }}
			</p>
			<v-alert type="warning" variant="tonal" class="mb-4" :title="$t('vote.notYouTitle')">{{
				$t("vote.notYouText")
			}}</v-alert>
			<v-btn color="primary" block :to="{ name: 'items' }">{{ $t("vote.backToItems") }}</v-btn>
		</v-card>

		<v-card v-else-if="item.status !== BallotItemStatus.Open" class="pa-6">
			<h1 class="voxa-heading text-primary mb-2" style="font-size: 1.4rem">{{ item.title }}</h1>
			<p>{{ item.status === BallotItemStatus.Closed ? $t("vote.closed") : $t("vote.notOpen") }}</p>
		</v-card>

		<!-- Confirm the choice. -->
		<template v-else-if="step === 'confirm'">
			<h1 class="voxa-heading text-primary text-headline-small mb-4">{{ $t("vote.confirmTitle") }}</h1>
			<v-card class="pa-5 mb-4">
				<p class="voxa-eyebrow text-medium-emphasis">{{ $t("vote.itemNumber", { n: item.position }) }}</p>
				<p class="text-title-large font-weight-bold mb-5">{{ item.title }}</p>
				<p class="voxa-eyebrow text-medium-emphasis mb-1">{{ $t("vote.yourChoice") }}</p>
				<ul class="voxa-chosen">
					<li v-for="label in chosenLabels" :key="label" class="voxa-heading text-headline-small text-primary">
						<v-icon icon="mdi-check-circle" size="28" class="me-2" />{{ label }}
					</li>
				</ul>
				<template v-if="voter.codes.length > 1">
					<p class="text-body-small text-medium-emphasis mt-4">{{ $t("vote.countsFor") }}</p>
					<p class="font-weight-bold">{{ $t("vote.codeCount", selected.length) }}</p>
					<p class="text-body-medium">{{ selected.map(maskCode).join(", ") }}</p>
				</template>
			</v-card>
			<v-alert type="info" variant="tonal" class="mb-4">{{ $t("vote.finalNotice") }}</v-alert>
			<v-alert v-if="action.error.value" type="error" variant="tonal" class="mb-4">{{ errorText }}</v-alert>
			<action-bar>
				<v-btn color="primary" size="x-large" block :loading="action.pending.value" @click="send">{{
					$t("vote.send")
				}}</v-btn>
				<v-btn variant="text" block @click="step = 'choose'">{{ $t("vote.back") }}</v-btn>
			</action-bar>
		</template>

		<!-- Choose. -->
		<template v-else>
			<item-progress :items="session.items" :position="item.position" class="mb-4" />
			<p class="text-label-large text-medium-emphasis">
				{{ $t("vote.itemOf", { n: item.position, total: session.items.length }) }}
			</p>
			<h1 class="voxa-heading text-headline-medium mt-1 mb-3">{{ item.title }}</h1>
			<p v-if="item.description" class="text-body-large mb-2">{{ item.description }}</p>

			<template v-if="item.kind === AgendaItemKind.Proposal">
				<h2 class="text-title-medium font-weight-bold mt-8 mb-3">{{ $t("vote.whatDoYouVote") }}</h2>
				<div role="radiogroup" class="d-flex flex-column ga-3">
					<button
						v-for="option in item.options"
						:key="option.id"
						type="button"
						role="radio"
						class="voxa-choice"
						:aria-checked="picked.includes(option.id)"
						@click="picked = [option.id]">
						<v-icon
							:icon="picked.includes(option.id) ? 'mdi-check-circle' : 'mdi-radiobox-blank'"
							:color="picked.includes(option.id) ? undefined : 'primary'" />
						<span class="d-flex flex-column">
							<span class="font-weight-bold">{{ optionLabel(option, t) }}</span>
							<span class="text-body-small text-medium-emphasis">{{ $t(`vote.hint.${option.role}`) }}</span>
						</span>
					</button>
				</div>
			</template>

			<template v-else>
				<div class="d-flex align-center mt-8 mb-3">
					<h2 class="text-title-medium font-weight-bold">{{ $t("vote.candidates") }}</h2>
					<v-spacer />
					<span class="text-body-small text-medium-emphasis">{{
						$t("vote.chosenOf", { n: candidatesPicked, seats: item.seats })
					}}</span>
				</div>
				<p class="text-body-medium mb-3">{{ $t("vote.seats", { seats: item.seats }) }}</p>
				<div class="d-flex flex-column ga-3">
					<button
						v-for="option in candidates"
						:key="option.id"
						type="button"
						class="voxa-choice"
						:aria-pressed="picked.includes(option.id)"
						:disabled="blankPicked || (candidatesPicked >= item.seats && !picked.includes(option.id))"
						@click="toggle(option.id)">
						<v-icon
							:icon="picked.includes(option.id) ? 'mdi-checkbox-marked' : 'mdi-checkbox-blank-outline'"
							color="primary" />
						<span class="d-flex flex-column">
							<span class="font-weight-bold">{{ option.label }}</span>
							<span v-if="option.note" class="text-body-small text-medium-emphasis">{{ option.note }}</span>
						</span>
					</button>
					<button v-if="blank" type="button" class="voxa-choice" :aria-pressed="blankPicked" @click="toggleBlank">
						<v-icon :icon="blankPicked ? 'mdi-checkbox-marked' : 'mdi-checkbox-blank-outline'" color="primary" />
						<span class="d-flex flex-column">
							<span class="font-weight-bold">{{ $t("vote.blank") }}</span>
							<span class="text-body-small text-medium-emphasis">{{ $t("vote.blankHint") }}</span>
						</span>
					</button>
				</div>
			</template>

			<template v-if="available.length > 1">
				<h2 class="text-title-medium mt-6 mb-1">{{ $t("vote.forWhich") }}</h2>
				<p class="text-body-medium text-medium-emphasis mb-2">{{ $t("vote.forWhichHelp") }}</p>
				<v-chip-group v-model="selected" multiple column>
					<v-chip
						v-for="code in available"
						:key="code"
						:value="code"
						filter
						:variant="selected.includes(code) ? 'flat' : 'outlined'"
						:color="selected.includes(code) ? 'primary-container' : undefined"
						size="large">
						{{ maskCode(code) }}
					</v-chip>
				</v-chip-group>
			</template>

			<action-bar>
				<v-btn
					color="primary"
					size="x-large"
					block
					:disabled="picked.length === 0 || selected.length === 0"
					@click="step = 'confirm'">
					{{ $t("vote.toConfirm") }}
				</v-btn>
				<p class="text-body-small text-medium-emphasis text-center">{{ $t("vote.once") }}</p>
			</action-bar>
		</template>
	</div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter } from "vue-router"
import ActionBar from "@/components/ActionBar.vue"
import ItemProgress from "@/components/ItemProgress.vue"
import { AgendaItemKind, BallotItemStatus, OptionRole } from "@/logic/api"
import { optionLabel } from "@/services/optionLabel"
import { useAsyncAction } from "@/services/useAsyncAction"
import { maskCode } from "@/services/votingCode"
import { useVoterStore } from "@/store/VoterStore"

const props = defineProps<{ id: string }>()
const voter = useVoterStore()
const router = useRouter()
const { t } = useI18n()
const action = useAsyncAction<void>()
const step = ref<"choose" | "confirm" | "done">("choose")
const picked = ref<string[]>([])
const conflict = ref(false)
const selected = ref<string[]>([])
const counted = ref(0)

const session = computed(() => voter.session)
const item = computed(() => session.value?.items.find((i) => i.id === props.id.toLowerCase()))
/** The codes on this device that can still vote on this item; all of them are selected until the voter unticks one. */
const available = computed(() => (item.value ? voter.openFor(item.value.id) : []))
watch(
	available,
	(codes, before) => {
		const added = codes.filter((c) => !before?.includes(c))
		selected.value = [...selected.value.filter((c) => codes.includes(c)), ...added]
	},
	{ immediate: true }
)
const candidates = computed(() => item.value?.options.filter((o) => o.role === OptionRole.Candidate) ?? [])
const blank = computed(() => item.value?.options.find((o) => o.role === OptionRole.Blank))
const blankPicked = computed(() => !!blank.value && picked.value.includes(blank.value.id))
const candidatesPicked = computed(() => picked.value.filter((id) => id !== blank.value?.id).length)
const chosenLabels = computed(
	() => item.value?.options.filter((o) => picked.value.includes(o.id)).map((o) => optionLabel(o, t)) ?? []
)

const errorText = computed(() => {
	const kind = action.error.value?.kind
	if (kind === "authorization") return t("vote.closedMeanwhile")
	return action.error.value ? t(action.error.value.messageKey) : ""
})

onMounted(async () => {
	if (!voter.signedIn) return void router.replace({ name: "start" })
	await voter.refresh()
})

function toggle(id: string): void {
	picked.value = picked.value.includes(id) ? picked.value.filter((p) => p !== id) : [...picked.value, id]
}

function toggleBlank(): void {
	if (!blank.value) return
	picked.value = blankPicked.value ? [] : [blank.value.id]
}

async function send(): Promise<void> {
	if (!item.value) return
	const itemId = item.value.id
	const forCodes = [...selected.value]
	await action.run(() => voter.vote(itemId, picked.value, forCodes))
	if (!action.error.value) {
		counted.value = forCodes.length
		step.value = "done"
	} else if (action.error.value.kind === "conflict" && available.value.length === 0) conflict.value = true
}

/** Back to the choice for the codes that have not voted on this item yet. */
function again(): void {
	picked.value = []
	selected.value = [...available.value]
	step.value = "choose"
}
</script>

<style>
@layer app {
	.voxa-chosen {
		margin: 0;
		padding: 0;
		list-style: none;
	}

	.voxa-chosen li {
		display: flex;
		align-items: center;
	}

	.voxa-chosen li + li {
		margin-top: 4px;
	}
}
</style>
