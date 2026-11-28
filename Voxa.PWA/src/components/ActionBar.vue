<template>
	<div class="voxa-action-bar">
		<slot />
	</div>
</template>

<script setup lang="ts">
/** The main action of a voter screen, kept at the bottom of the screen within thumb reach while the page scrolls. */
</script>

<style>
@layer app {
	.voxa-action-bar {
		position: sticky;
		bottom: 0;
		z-index: 1;
		display: flex;
		flex-direction: column;
		gap: 8px;
		margin: 24px -16px 0;
		padding: 12px 16px calc(12px + env(safe-area-inset-bottom, 0px));
		border-top: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
		background: rgb(var(--v-theme-surface));
	}
}
</style>
