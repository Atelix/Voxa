<template>
	<div class="d-flex flex-wrap align-center ga-2 mb-2">
		<h1 class="voxa-heading text-primary text-headline-medium flex-grow-1">{{ $t("board.meetings.title") }}</h1>
		<v-btn color="primary" size="large" prepend-icon="mdi-plus" @click="dialog = true">{{
			$t("board.meetings.new")
		}}</v-btn>
	</div>
	<p class="text-body-medium text-medium-emphasis mb-6">{{ $t("board.meetings.lead") }}</p>

	<v-skeleton-loader v-if="loader.loading.value && !loader.data.value" type="card@2" />
	<v-alert v-else-if="loader.error.value" type="error" variant="tonal">{{ $t(loader.error.value.messageKey) }}</v-alert>
	<template v-else>
		<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.meetings.upcoming") }}</h2>
		<v-card v-if="!upcoming.length" class="pa-6 text-center text-medium-emphasis mb-6">{{
			$t("board.meetings.none")
		}}</v-card>
		<!-- The whole card opens the meeting, in the phase it is in. -->
		<v-card
			v-for="meeting in upcoming"
			:key="meeting.id"
			:to="meetingLink(meeting)"
			class="voxa-meeting-card pa-5 mb-4">
			<div class="d-flex flex-wrap align-center ga-4">
				<div class="flex-grow-1" style="min-width: 0; flex-basis: 280px">
					<div class="d-flex flex-wrap align-center ga-2 mb-1">
						<h3 class="voxa-heading text-primary text-title-large">{{ meeting.name }}</h3>
						<status-chip :tone="meetingTone(meeting.status)">{{ $t(`board.status.${meeting.status}`) }}</status-chip>
					</div>
					<p class="text-body-medium text-medium-emphasis">
						{{ formatDateTime(meeting.startsAt) }}<span v-if="meeting.location"> · {{ meeting.location }}</span> ·
						{{ $t("board.meetings.items", { n: meeting.itemCount }) }}
					</p>
				</div>
				<div style="flex: 0 1 280px">
					<p class="text-body-medium mb-2">{{ progressLine(meeting) }}</p>
					<v-progress-linear
						:model-value="(meetingProgress(meeting).done / meetingProgress(meeting).total) * 100"
						color="primary"
						height="6"
						rounded
						aria-hidden="true" />
				</div>
				<v-icon icon="mdi-chevron-right" aria-hidden="true" />
			</div>
		</v-card>

		<h2 class="text-title-medium font-weight-bold mt-8 mb-3">{{ $t("board.meetings.archive") }}</h2>
		<v-card>
			<v-table>
				<thead>
					<tr>
						<th>{{ $t("board.meetings.meeting") }}</th>
						<th>{{ $t("board.meetings.date") }}</th>
						<th>{{ $t("board.meetings.itemsHeader") }}</th>
						<th>{{ $t("board.meetings.turnout") }}</th>
						<th>
							<span class="d-sr-only">{{ $t("board.meetings.actions") }}</span>
						</th>
					</tr>
				</thead>
				<tbody>
					<tr v-if="!archived.length">
						<td colspan="5" class="text-medium-emphasis">{{ $t("board.meetings.archiveEmpty") }}</td>
					</tr>
					<tr v-for="meeting in archived" :key="meeting.id">
						<td>{{ meeting.name }}</td>
						<td>{{ formatDate(meeting.startsAt) }}</td>
						<td>{{ meeting.itemCount }}</td>
						<td>{{ $t("board.meetings.turnoutValue", { used: meeting.codesUsed, issued: meeting.codesIssued }) }}</td>
						<td class="text-right">
							<v-btn variant="text" :to="{ name: 'after', params: { id: meeting.id } }">{{
								$t("board.meetings.results")
							}}</v-btn>
							<v-btn variant="text" :loading="copying === meeting.id" @click="copy(meeting.id)">{{
								$t("board.meetings.copy")
							}}</v-btn>
						</td>
					</tr>
				</tbody>
			</v-table>
		</v-card>
		<p class="text-body-medium text-medium-emphasis mt-2">{{ $t("board.meetings.archiveNote") }}</p>

		<!-- Trying Voxa out comes last: it is not part of the normal work. -->
		<v-card v-if="board.trialMode" variant="outlined" class="voxa-trial pa-5 mt-8">
			<div class="d-flex flex-wrap align-center ga-4">
				<p class="flex-grow-1" style="flex-basis: 280px">
					<strong>{{ $t("board.meetings.trialTitle") }}</strong> {{ $t("board.meetings.trialText") }}
				</p>
				<v-btn
					variant="tonal"
					color="primary"
					prepend-icon="mdi-flask-outline"
					:loading="demo.pending.value"
					@click="createDemo"
					>{{ $t("board.meetings.demo") }}</v-btn
				>
			</div>
		</v-card>
	</template>

	<meeting-dialog v-model="dialog" :meeting="null" @saved="onCreated" />
	<v-snackbar v-model="snackbar" timeout="4000">{{ snackbarText }}</v-snackbar>
</template>

<script setup lang="ts">
import StatusChip from "@/components/StatusChip.vue"
import { meetingTone } from "@/services/statusTone"
import { computed, onMounted, ref } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter, type RouteLocationRaw } from "vue-router"
import MeetingDialog from "@/components/MeetingDialog.vue"
import { MeetingStatus, type MeetingModel, type MeetingSummaryModel } from "@/logic/api"
import { formatDate, formatDateTime } from "@/services/format"
import { meetingProgress } from "@/services/meetingSteps"
import { useApi } from "@/services/useApi"
import { useAsyncAction } from "@/services/useAsyncAction"
import { useLoader } from "@/services/useLoader"
import { useBoardStore } from "@/store/BoardStore"

const api = useApi()
const board = useBoardStore()
const router = useRouter()
const { t } = useI18n()
const loader = useLoader(async () => (await api.admin.adminMeetingsList()).data)
const upcoming = computed(() => (loader.data.value ?? []).filter((m) => m.status !== MeetingStatus.Archived))
const archived = computed(() => (loader.data.value ?? []).filter((m) => m.status === MeetingStatus.Archived))
const dialog = ref(false)
const copying = ref<string | null>(null)
const demo = useAsyncAction<MeetingModel>()
const snackbar = ref(false)
const snackbarText = ref("")

onMounted(() => void loader.load())

/** Prepare until the meeting day; on the day (and after, until archived) the card opens the meeting phase. */
function meetingLink(meeting: MeetingSummaryModel): RouteLocationRaw {
	const day = new Date(meeting.startsAt)
	day.setHours(0, 0, 0, 0)
	const onTheDay = meeting.status === MeetingStatus.Ready && Date.now() >= day.getTime()
	return { name: onTheDay ? "live" : "meeting", params: { id: meeting.id } }
}

function progressLine(meeting: MeetingSummaryModel): string {
	const progress = meetingProgress(meeting)
	if (!progress.next) return t("board.meetings.readyLine")
	return t("board.meetings.nextLine", {
		done: progress.done,
		total: progress.total,
		step: t(`board.meetings.nextStep.${progress.next}`),
	})
}

async function onCreated(meeting: MeetingModel): Promise<void> {
	dialog.value = false
	await router.push({ name: "meeting", params: { id: meeting.id } })
}

async function copy(id: string): Promise<void> {
	copying.value = id
	try {
		const copy = (await api.admin.adminMeetingsCopyCreate(id)).data
		await router.push({ name: "meeting", params: { id: copy.id } })
	} catch {
		snackbarText.value = t("apiError.unknown")
		snackbar.value = true
	} finally {
		copying.value = null
	}
}

async function createDemo(): Promise<void> {
	const meeting = await demo.run(async () => (await api.admin.adminDataDemoCreate()).data)
	if (meeting) {
		snackbarText.value = t("board.meetings.demoCreated")
		snackbar.value = true
		await loader.load()
	}
}
</script>
