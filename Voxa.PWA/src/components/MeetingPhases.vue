<template>
	<div class="mb-6">
		<v-btn variant="text" prepend-icon="mdi-arrow-left" class="px-0 mb-2" :to="{ name: 'meetings' }" exact>{{
			$t("board.nav.meetings")
		}}</v-btn>
		<div class="d-flex flex-wrap align-end ga-4 mb-4">
			<div class="flex-grow-1" style="min-width: 0">
				<div class="d-flex flex-wrap align-center ga-2 mb-1">
					<h1 class="voxa-heading text-primary text-headline-medium">{{ meeting.name }}</h1>
					<status-chip :tone="meetingTone(meeting.status)">{{ $t(`board.status.${meeting.status}`) }}</status-chip>
				</div>
				<p class="text-body-large text-medium-emphasis">
					{{ formatDateTime(meeting.startsAt) }}<span v-if="meeting.location"> · {{ meeting.location }}</span>
				</p>
			</div>
			<!-- The next action; on a phone it moves to the bar at the bottom of the screen (BoardActionBar). -->
			<div v-if="$slots.action && !smAndDown" class="d-flex flex-wrap ga-2">
				<slot name="action" />
			</div>
		</div>
		<v-tabs
			:model-value="phase"
			color="primary"
			:grow="smAndDown"
			height="56"
			class="voxa-phases"
			:aria-label="$t('board.phase.label')">
			<v-tab v-if="!archived" value="prep" :to="{ name: 'meeting', params: { id: meeting.id } }">
				<span class="voxa-phases__tab">
					<span>{{ $t("board.phase.prep") }}</span>
					<span v-if="progress" class="voxa-phases__sub">{{ progress }}</span>
				</span>
			</v-tab>
			<v-tab v-if="!archived" value="live" :to="{ name: 'live', params: { id: meeting.id } }">{{
				$t("board.phase.live")
			}}</v-tab>
			<v-tab value="after" :to="{ name: 'after', params: { id: meeting.id } }">{{ $t("board.phase.after") }}</v-tab>
		</v-tabs>
	</div>
</template>

<script setup lang="ts">
import { computed } from "vue"
import { useDisplay } from "vuetify"
import StatusChip from "@/components/StatusChip.vue"
import { MeetingStatus, type MeetingModel } from "@/logic/api"
import { formatDateTime } from "@/services/format"
import { meetingTone } from "@/services/statusTone"

/**
 * The top of every meeting screen: the meeting, its next action and the three phases (prepare, on the day,
 * afterwards), so the board only sees what belongs to the phase it is in.
 */
const props = defineProps<{
	meeting: Pick<MeetingModel, "id" | "name" | "status" | "startsAt" | "location">
	phase: "prep" | "live" | "after"
	/** "3 of 4 done", shown under the prepare tab. */
	progress?: string
}>()
const { smAndDown } = useDisplay()
const archived = computed(() => props.meeting.status === MeetingStatus.Archived)
</script>

<style>
@layer app {
	.voxa-phases {
		border-bottom: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
	}

	.voxa-phases .v-tab {
		min-height: 48px;
	}

	.voxa-phases__tab {
		display: flex;
		flex-direction: column;
		align-items: center;
		line-height: 1.25;
	}

	.voxa-phases__sub {
		font-size: 0.8125rem;
		font-weight: 600;
		opacity: 0.8;
	}
}
</style>
