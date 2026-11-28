<template>
	<div
		class="voxa-result-bars d-flex flex-column"
		:class="{ 'voxa-result-bars--large': large, 'voxa-result-bars--stage': stage }">
		<div v-for="option in rows" :key="option.optionId">
			<div class="d-flex align-center mb-1 voxa-result-bars__label">
				<span class="font-weight-bold">{{ optionLabel(option, t) }}</span>
				<v-icon
					v-if="option.elected"
					icon="mdi-check-decagram"
					:color="stage ? 'accent' : 'success'"
					class="ml-2"
					:aria-label="$t('board.result.elected')" />
				<v-spacer />
				<span class="voxa-result-bars__value">{{ percentage(option.votes.total, base) }}</span>
				<span class="voxa-result-bars__count ml-2">{{ $t("board.result.votes", option.votes.total) }}</span>
			</div>
			<div class="voxa-result-bars__track">
				<div
					class="voxa-result-bars__bar"
					:class="`voxa-result-bars__bar--${tone(option)}`"
					:style="{ width: width(option.votes.total) }" />
			</div>
		</div>
	</div>
</template>

<script setup lang="ts">
import { computed } from "vue"
import { useI18n } from "vue-i18n"
import { OptionRole, ResultOutcome, type OptionResultModel, type ResultModel } from "@/logic/api"
import { percentage } from "@/services/format"
import { optionLabel } from "@/services/optionLabel"

/**
 * The votes per option as bars. Only the option that decided the outcome is highlighted, so colour carries meaning;
 * `stage` draws the bars on the primary colour of the hall screen.
 */
const props = defineProps<{ result: ResultModel; large?: boolean; stage?: boolean }>()
const { t } = useI18n()
const rows = computed(() => props.result.options)
// Bars are a share of the ballots; abstentions and blank votes are shown but do not count for the outcome.
const base = computed(() => Math.max(props.result.ballots.total, 1))

function width(n: number): string {
	return `${Math.min(100, (n / base.value) * 100).toFixed(1)}%`
}

function tone(option: OptionResultModel): "winner" | "neutral" | "other" {
	if (option.role === OptionRole.Abstain || option.role === OptionRole.Blank) return "neutral"
	const outcome = props.result.outcome
	if (option.elected) return "winner"
	if (outcome === ResultOutcome.Adopted && option.role === OptionRole.For) return "winner"
	if (outcome === ResultOutcome.Rejected && option.role === OptionRole.Against) return "winner"
	return "other"
}
</script>

<style>
@layer app {
	.voxa-result-bars {
		gap: 12px;
	}

	.voxa-result-bars__count {
		opacity: 0.7;
		font-size: 0.875em;
	}

	.voxa-result-bars__value {
		font-variant-numeric: tabular-nums;
		font-weight: 600;
	}

	.voxa-result-bars__track {
		height: 14px;
		border-radius: 4px;
		background: rgba(var(--v-border-color), 0.08);
		overflow: hidden;
	}

	.voxa-result-bars__bar {
		height: 100%;
		border-radius: 4px;
	}

	.voxa-result-bars__bar--winner {
		background: rgb(var(--v-theme-primary));
	}

	.voxa-result-bars__bar--other {
		background: rgba(var(--v-theme-primary), 0.45);
	}

	.voxa-result-bars__bar--neutral {
		background: rgba(var(--v-theme-on-surface), 0.3);
	}

	.voxa-result-bars--large {
		gap: 2.2vw;
	}

	.voxa-result-bars--large .voxa-result-bars__label {
		font-size: clamp(1.2rem, 2.2vw, 2.4rem);
	}

	.voxa-result-bars--large .voxa-result-bars__value {
		font-family: var(--voxa-heading-font, "Montserrat"), system-ui, sans-serif;
		font-size: 1.3em;
	}

	.voxa-result-bars--large .voxa-result-bars__track {
		height: clamp(20px, 3vw, 48px);
		border-radius: 8px;
	}

	.voxa-result-bars--large .voxa-result-bars__bar {
		border-radius: 8px;
	}

	/* On the hall screen's primary background. */
	.voxa-result-bars--stage .voxa-result-bars__track {
		background: rgba(var(--v-theme-on-primary), 0.12);
	}

	.voxa-result-bars--stage .voxa-result-bars__bar--winner {
		background: rgb(var(--v-theme-accent));
	}

	.voxa-result-bars--stage .voxa-result-bars__bar--other {
		background: rgba(var(--v-theme-on-primary), 0.5);
	}

	.voxa-result-bars--stage .voxa-result-bars__bar--neutral {
		background: rgba(var(--v-theme-on-primary), 0.25);
	}
}
</style>
