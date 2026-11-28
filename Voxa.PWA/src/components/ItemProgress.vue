<template>
	<div class="voxa-item-progress" role="img" :aria-label="$t('vote.itemOf', { n: position, total: items.length })">
		<span
			v-for="item in items"
			:key="item.id"
			:class="{
				done: item.status === BallotItemStatus.Voted,
				current: item.position === position,
			}" />
	</div>
</template>

<script setup lang="ts">
import { BallotItemStatus, type BallotItemModel } from "@/logic/api"

/** A strip with one segment per agenda item: voted items filled, the current one in the accent colour. */
defineProps<{ items: BallotItemModel[]; position: number }>()
</script>

<style>
@layer app {
	.voxa-item-progress {
		display: flex;
		gap: 4px;
	}

	.voxa-item-progress span {
		flex: 1;
		height: 4px;
		border-radius: 4px;
		background: rgba(var(--v-border-color), 0.16);
	}

	.voxa-item-progress span.done {
		background: rgb(var(--v-theme-primary));
	}

	.voxa-item-progress span.current {
		background: rgb(var(--v-theme-accent));
	}
}
</style>
