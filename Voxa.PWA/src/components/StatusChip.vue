<template>
	<span class="voxa-status text-body-medium" :class="look">
		<span v-if="tone === 'live'" class="voxa-live-dot" aria-hidden="true" />
		<slot />
	</span>
</template>

<script setup lang="ts">
import { computed } from "vue"
import type { StatusTone } from "@/services/statusTone"

/**
 * A meeting's or agenda item's status as quiet text, with one look per tone on every screen (services/statusTone.ts):
 * only what is open right now stands out, so statuses never compete with the screen's buttons.
 */
const props = defineProps<{ tone: StatusTone }>()

const look = computed(() => {
	switch (props.tone) {
		case "live":
			return "text-primary font-weight-bold"
		case "done":
			return "text-success font-weight-medium"
		case "active":
			return "text-primary font-weight-medium"
		default:
			return "text-medium-emphasis"
	}
})
</script>

<style>
@layer app {
	.voxa-status {
		display: inline-flex;
		align-items: center;
		white-space: nowrap;
	}
}
</style>
