<template>
	<v-skeleton-loader v-if="loader.loading.value && !live" type="heading, card, card" />
	<v-alert v-else-if="loader.error.value && !live" type="error" variant="tonal">{{
		$t(loader.error.value.messageKey)
	}}</v-alert>
	<template v-else-if="live">
		<meeting-phases :meeting="live.meeting" phase="after" />

		<div class="voxa-after">
			<h2 class="text-title-large font-weight-bold">{{ $t("board.after.results") }}</h2>
			<v-card>
				<p v-if="!live.items.length" class="pa-5 text-medium-emphasis">{{ $t("board.item.none") }}</p>
				<ol class="voxa-after__list">
					<li v-for="item in live.items" :key="item.id" class="voxa-after__item">
						<span class="voxa-heading text-title-medium text-medium-emphasis voxa-after__n">{{ item.position }}</span>
						<span class="voxa-after__title text-body-large">{{ item.title }}</span>
						<v-btn
							v-if="item.state === AgendaItemState.Closed"
							variant="text"
							color="primary"
							:to="{ name: 'result', params: { id: item.id } }"
							>{{ $t("board.live.result") }}</v-btn
						>
						<span v-else class="text-body-medium text-medium-emphasis">{{ $t("board.after.notClosed") }}</span>
					</li>
				</ol>
			</v-card>

			<p v-if="archived" class="text-body-medium text-medium-emphasis">{{ $t("board.after.archivedNote") }}</p>

			<!-- The irreversible end of a meeting, apart from everything else. -->
			<section v-else class="voxa-danger mt-8">
				<template v-if="live.meeting.status === MeetingStatus.Ready">
					<h2 class="text-title-medium font-weight-bold mb-1">{{ $t("board.meeting.archive") }}</h2>
					<p class="mb-1">{{ $t("board.meeting.archiveText") }}</p>
					<p v-if="openCount" class="text-body-medium mb-3">{{ $t("board.after.stillOpen", openCount) }}</p>
					<v-btn color="error" variant="outlined" class="mt-2" @click="confirmArchive = true">{{
						$t("board.after.archiveButton")
					}}</v-btn>
				</template>
				<template v-else>
					<h2 class="text-title-medium font-weight-bold mb-1">{{ $t("board.meeting.delete") }}</h2>
					<p class="mb-3">{{ $t("board.meeting.deleteText") }}</p>
					<v-btn color="error" variant="outlined" @click="confirmDelete = true">{{
						$t("board.after.deleteButton")
					}}</v-btn>
				</template>
			</section>
		</div>

		<confirm-dialog
			v-model="confirmArchive"
			:title="$t('board.meeting.archive')"
			:text="$t('board.meeting.archiveConfirm')"
			:confirm="$t('board.meeting.archive')"
			@confirm="archive" />
		<confirm-dialog
			v-model="confirmDelete"
			:title="$t('board.meeting.delete')"
			:text="$t('board.meeting.deleteConfirm')"
			:confirm="$t('board.meeting.delete')"
			@confirm="remove" />
		<v-snackbar v-model="snackbar" timeout="4000">{{ snackbarText }}</v-snackbar>
	</template>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter } from "vue-router"
import ConfirmDialog from "@/components/ConfirmDialog.vue"
import MeetingPhases from "@/components/MeetingPhases.vue"
import { AgendaItemState, MeetingStatus } from "@/logic/api"
import { normalizeApiError } from "@/logic/ApiError"
import { useApi } from "@/services/useApi"
import { useLoader } from "@/services/useLoader"

/** After the meeting: the results per item, and archiving (or deleting a draft), apart from the other work. */
const props = defineProps<{ id: string }>()
const api = useApi()
const router = useRouter()
const { t } = useI18n()
const loader = useLoader(async () => (await api.admin.adminMeetingsLiveList(props.id)).data)
const live = computed(() => loader.data.value)
const archived = computed(() => live.value?.meeting.status === MeetingStatus.Archived)
const openCount = computed(() => live.value?.items.filter((i) => i.state !== AgendaItemState.Closed).length ?? 0)
const confirmArchive = ref(false)
const confirmDelete = ref(false)
const snackbar = ref(false)
const snackbarText = ref("")

onMounted(() => void loader.load())

async function run(action: () => Promise<unknown>, done?: string): Promise<boolean> {
	try {
		await action()
		if (done) {
			snackbarText.value = done
			snackbar.value = true
		}
		return true
	} catch (error) {
		const normalized = normalizeApiError(error)
		snackbarText.value = normalized.problem?.detail ?? t(normalized.messageKey)
		snackbar.value = true
		return false
	}
}

async function archive(): Promise<void> {
	if (await run(() => api.admin.adminMeetingsArchiveCreate(props.id), t("board.meeting.archived"))) await loader.load()
}

async function remove(): Promise<void> {
	if (await run(() => api.admin.adminMeetingsDelete(props.id))) await router.replace({ name: "meetings" })
}
</script>

<style>
@layer app {
	.voxa-after {
		display: flex;
		flex-direction: column;
		gap: 16px;
		max-width: 760px;
	}

	.voxa-after__list {
		margin: 0;
		padding: 0;
		list-style: none;
	}

	.voxa-after__item {
		display: flex;
		flex-wrap: wrap;
		align-items: center;
		gap: 8px 16px;
		min-height: 64px;
		padding: 10px 20px;
	}

	.voxa-after__item + .voxa-after__item {
		border-top: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
	}

	.voxa-after__n {
		width: 2rem;
	}

	.voxa-after__title {
		flex: 1 1 200px;
	}
}
</style>
