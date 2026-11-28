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
