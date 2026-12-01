<template>
	<section class="voxa-step" :class="`voxa-step--${state}`">
		<h2 class="voxa-step__heading">
			<button
				type="button"
				class="voxa-step__head"
				:aria-expanded="open"
				:aria-controls="bodyId"
				@click="emit('update:open', !open)">
				<span class="voxa-step__badge" aria-hidden="true">
					<v-icon v-if="state === 'done'" icon="mdi-check" size="20" />
					<template v-else>{{ number }}</template>
				</span>
				<span class="voxa-step__text">
					<span class="voxa-step__title">{{ title }}</span>
					<span class="voxa-step__summary">{{ summary }}</span>
				</span>
				<span class="d-sr-only">{{ $t(`board.steps.state.${state}`) }}</span>
				<v-icon :icon="open ? 'mdi-chevron-up' : 'mdi-chevron-down'" aria-hidden="true" />
			</button>
		</h2>
		<div v-if="open" :id="bodyId" class="voxa-step__body">
			<slot />
		</div>
	</section>
</template>

<script setup lang="ts">
import { useId } from "vue"
import type { StepState } from "@/services/meetingSteps"

/** One step of preparing a meeting: a header with its state and a one-line summary, and its work when open. */
defineProps<{ number: number; title: string; summary: string; state: StepState; open: boolean }>()
const emit = defineEmits<{ "update:open": [boolean] }>()
const bodyId = `voxa-step-${useId()}`
</script>

<style>
@layer app {
	.voxa-step + .voxa-step {
		border-top: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
	}

	.voxa-step__heading {
		margin: 0;
		font: inherit;
	}

	.voxa-step__head {
		display: flex;
		align-items: center;
		gap: 16px;
		width: 100%;
		min-height: 72px;
		padding: 14px 20px;
		border: 0;
		background: transparent;
		color: inherit;
		font: inherit;
		text-align: left;
		cursor: pointer;
	}

	.voxa-step__head:hover {
		background: rgba(var(--v-theme-on-surface), 0.04);
	}

	.voxa-step__badge {
		display: flex;
		flex-shrink: 0;
		align-items: center;
		justify-content: center;
		width: 32px;
		height: 32px;
		border-radius: 50%;
		font-weight: 700;
		background: rgba(var(--v-theme-on-surface), 0.08);
		color: rgba(var(--v-theme-on-surface), var(--v-medium-emphasis-opacity));
	}

	.voxa-step--done .voxa-step__badge {
		background: rgb(var(--v-theme-success));
		color: rgb(var(--v-theme-on-success));
	}

	.voxa-step--next .voxa-step__badge {
		background: rgb(var(--v-theme-primary));
		color: rgb(var(--v-theme-on-primary));
	}

	.voxa-step__text {
		display: flex;
		flex: 1;
		flex-direction: column;
		min-width: 0;
	}

	.voxa-step__title {
		font-weight: 700;
	}

	.voxa-step__summary {
		font-size: 0.9375rem;
		color: rgba(var(--v-theme-on-surface), var(--v-medium-emphasis-opacity));
	}

	.voxa-step__body {
		padding: 0 20px 20px 68px;
	}

	@media (max-width: 599px) {
		.voxa-step__head {
			gap: 12px;
			padding: 14px 16px;
		}

		.voxa-step__body {
			padding: 0 16px 16px;
		}
	}
}
</style>
