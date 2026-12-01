<template>
	<div v-if="smAndDown" class="voxa-board-bar voxa-no-print">
		<slot />
	</div>
</template>

<script setup lang="ts">
import { useDisplay } from "vuetify"

/**
 * On a phone, a board screen's next action sits at the bottom of the screen, above the bottom navigation and within
 * thumb reach while the page scrolls. On larger screens the action stays at the top (MeetingPhases).
 */
const { smAndDown } = useDisplay()
</script>

<style>
@layer app {
	.voxa-board-bar {
		position: sticky;
		/* Vuetify's layout sets this on v-main: the height of the bottom navigation. */
		bottom: var(--v-layout-bottom, 0px);
		z-index: 2;
		display: flex;
		flex-direction: column;
		gap: 8px;
		margin: 24px -16px 0;
		padding: 12px 16px;
		border-top: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
		background: rgb(var(--v-theme-surface));
	}
}
</style>
