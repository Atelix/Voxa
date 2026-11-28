<template>
	<v-chip size="small" :color="look.color" :variant="look.variant" :class="{ 'voxa-live': tone === 'live' }">
		<span v-if="tone === 'live'" class="voxa-live-dot" aria-hidden="true" />
		<slot />
	</v-chip>
</template>

<script setup lang="ts">
import { computed } from "vue"
import type { StatusTone } from "@/services/statusTone"

/** A meeting's or agenda item's status, with one look per tone on every screen (services/statusTone.ts). */
const props = defineProps<{ tone: StatusTone }>()

const look = computed(() => {
	switch (props.tone) {
		case "live":
			return { color: "primary", variant: "flat" as const }
		case "active":
			return { color: "primary", variant: "tonal" as const }
		case "done":
			return { color: "success", variant: "tonal" as const }
		default:
			return { color: undefined, variant: "tonal" as const }
	}
})
</script>

<style>
@layer app {
	/* The pulsing dot that marks something open right now, in the club's accent colour. */
	.voxa-live-dot {
		display: inline-block;
		width: 8px;
		height: 8px;
		margin-inline-end: 6px;
		border-radius: 50%;
		background: rgb(var(--v-theme-accent));
	}

	@media (prefers-reduced-motion: no-preference) {
		.voxa-live-dot {
			animation: voxa-pulse 1.6s ease-in-out infinite;
		}
	}

	@keyframes voxa-pulse {
		50% {
			opacity: 0.35;
		}
	}
}
</style>
