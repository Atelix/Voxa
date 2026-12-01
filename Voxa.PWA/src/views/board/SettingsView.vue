<template>
	<h1 class="voxa-heading text-primary text-headline-medium mb-1">{{ $t("board.settings.title") }}</h1>
	<p class="text-body-medium text-medium-emphasis mb-6">{{ $t("board.settings.lead") }}</p>

	<v-skeleton-loader v-if="loader.loading.value && !settings" type="card@3" />
	<v-alert v-else-if="loader.error.value && !settings" type="error" variant="tonal">{{
		$t(loader.error.value.messageKey)
	}}</v-alert>
	<template v-else-if="settings">
		<div class="voxa-settings">
			<nav class="voxa-settings__nav" :aria-label="$t('board.settings.sections')">
				<v-btn
					v-for="item in sections"
					:key="item.key"
					:variant="section === item.key ? 'tonal' : 'text'"
					:color="section === item.key ? 'primary' : undefined"
					:aria-current="section === item.key ? 'true' : undefined"
					class="voxa-settings__link"
					@click="section = item.key"
					>{{ item.label }}</v-btn
				>
			</nav>

			<div class="voxa-settings__main">
				<div v-if="section === 'club'" class="voxa-settings__pair">
					<div>
						<v-card class="pa-5 mb-4">
							<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.settings.club") }}</h2>
							<v-text-field v-model="form.clubName" :label="$t('board.settings.clubName')" />
							<v-text-field
								v-model="form.contactEmail"
								:label="$t('board.settings.contactEmail')"
								:hint="$t('board.settings.contactHint')"
								persistent-hint
								class="mb-2" />
							<v-select
								v-model="form.language"
								:items="languages"
								:label="$t('board.settings.language')"
								:hint="$t('board.settings.languageHint')"
								persistent-hint
								class="mt-4 mb-2" />
						</v-card>

						<v-card class="pa-5 mb-4">
							<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.settings.brand") }}</h2>
							<div class="voxa-field-row">
								<v-text-field v-model="form.primaryColor" :label="$t('board.settings.primary')">
									<template #append-inner
										><input v-model="form.primaryColor" type="color" :aria-label="$t('board.settings.primary')"
									/></template>
								</v-text-field>
								<v-text-field v-model="form.secondaryColor" :label="$t('board.settings.secondary')">
									<template #append-inner
										><input v-model="form.secondaryColor" type="color" :aria-label="$t('board.settings.secondary')"
									/></template>
								</v-text-field>
							</div>
							<v-alert v-if="lowContrast" type="warning" variant="tonal" density="compact" class="mb-4">{{
								$t("board.settings.contrast")
							}}</v-alert>
							<div class="voxa-field-row">
								<v-select
									v-model="form.headingFont"
									:items="settings.availableFonts"
									:label="$t('board.settings.headingFont')" />
								<v-select
									v-model="form.bodyFont"
									:items="settings.availableFonts"
									:label="$t('board.settings.bodyFont')" />
							</div>
							<div class="d-flex align-center ga-4">
								<div
									class="pa-2 rounded"
									style="border: 1px solid rgba(var(--v-border-color), 0.2); min-width: 120px; min-height: 64px">
									<img v-if="logoSrc" :src="logoSrc" alt="" style="max-height: 60px; max-width: 200px" />
									<span v-else class="text-medium-emphasis text-body-small">{{ $t("board.settings.noLogo") }}</span>
								</div>
								<v-btn
									variant="tonal"
									color="primary"
									:loading="logoAction.pending.value"
									@click="logoInput?.click()"
									>{{ $t("board.settings.uploadLogo") }}</v-btn
								>
								<v-btn v-if="logoUrl" variant="text" :disabled="logoAction.pending.value" @click="removeLogo">{{
									$t("common.delete")
								}}</v-btn>
								<input
									ref="logoInput"
									type="file"
									accept="image/png,image/jpeg,image/svg+xml,image/webp"
									hidden
									@change="uploadLogo" />
							</div>
							<p class="text-body-small text-medium-emphasis mt-2">{{ $t("board.settings.logoHint") }}</p>
						</v-card>

						<div class="d-flex flex-wrap ga-2">
							<v-btn color="primary" size="large" :loading="save.pending.value" @click="submit">{{
								$t("common.save")
							}}</v-btn>
						</div>
						<v-alert v-if="save.error.value" type="error" variant="tonal" class="mt-4">
							{{ $t(save.error.value.messageKey) }}
							<div v-if="save.error.value.problem?.detail" class="text-body-small">
								{{ save.error.value.problem.detail }}
							</div>
						</v-alert>
					</div>
					<div>
						<p class="voxa-eyebrow text-medium-emphasis mb-2">{{ $t("board.settings.preview") }}</p>
						<v-card class="overflow-hidden mb-6" :style="{ fontFamily: `'${form.bodyFont}'` }">
							<div class="pa-5" :style="{ background: preview.primary, color: preview['on-primary'] }">
								<div class="voxa-eyebrow" :style="{ color: form.secondaryColor, fontFamily: `'${form.headingFont}'` }">
									{{ form.clubName }}
								</div>
								<div class="voxa-heading" :style="{ fontFamily: `'${form.headingFont}'`, fontSize: '1.8rem' }">
									{{ $t("start.title") }}
								</div>
							</div>
							<div class="pa-5">
								<div class="mb-3">{{ $t("start.codeHelp") }}</div>
								<div
									class="rounded-lg text-center py-3 font-weight-bold"
									:style="{ background: preview.primary, color: preview['on-primary'] }">
									{{ $t("start.continue") }}
								</div>
							</div>
						</v-card>
					</div>
				</div>

				<template v-else-if="section === 'mail'">
					<v-card class="pa-5 mb-4">
						<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.settings.mail") }}</h2>
						<v-text-field v-model="form.mailFromName" :label="$t('board.settings.fromName')" />
						<v-text-field
							v-model="form.mailFromAddress"
							:label="$t('board.settings.fromAddress')"
							:hint="$t('board.settings.fromHint')"
							persistent-hint
							class="mb-2" />
						<v-text-field v-model="form.mailReplyTo" :label="$t('board.settings.replyTo')" />
					</v-card>

					<div class="d-flex flex-wrap ga-2">
						<v-btn color="primary" size="large" :loading="save.pending.value" @click="submit">{{
							$t("common.save")
						}}</v-btn>
					</div>
					<v-alert v-if="save.error.value" type="error" variant="tonal" class="mt-4">
						{{ $t(save.error.value.messageKey) }}
						<div v-if="save.error.value.problem?.detail" class="text-body-small">
							{{ save.error.value.problem.detail }}
						</div>
					</v-alert>
				</template>

				<template v-else-if="section === 'rules'">
					<v-card class="pa-5 mb-4">
						<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.settings.rules") }}</h2>
						<div class="voxa-field-row">
							<v-text-field
								v-model.number="form.advanceVotingMaxDays"
								type="number"
								min="0"
								:label="$t('board.settings.advanceDays')" />
							<v-text-field v-model="form.advanceVotingArticle" :label="$t('board.settings.article')" />
						</div>
						<div class="voxa-field-row">
							<v-select v-model="form.minorVoting" :items="minorOptions" :label="$t('board.settings.minors')" />
							<v-text-field
								v-model.number="form.adultAge"
								type="number"
								min="12"
								max="21"
								:label="$t('board.settings.adultAge')" />
						</div>
						<p class="text-body-small text-medium-emphasis">{{ $t("board.settings.secretNote") }}</p>
					</v-card>

					<div class="d-flex flex-wrap ga-2">
						<v-btn color="primary" size="large" :loading="save.pending.value" @click="submit">{{
							$t("common.save")
						}}</v-btn>
					</div>
					<v-alert v-if="save.error.value" type="error" variant="tonal" class="mt-4">
						{{ $t(save.error.value.messageKey) }}
						<div v-if="save.error.value.problem?.detail" class="text-body-small">
							{{ save.error.value.problem.detail }}
						</div>
					</v-alert>
				</template>

				<template v-else-if="section === 'members'">
					<v-card class="pa-5 mb-4">
						<h2 class="text-title-medium font-weight-bold mb-3">{{ $t("board.settings.members") }}</h2>
						<v-alert :type="settings.importApiConfigured ? 'success' : 'info'" variant="tonal" density="compact">
							{{ settings.importApiConfigured ? $t("board.settings.importApi") : $t("board.settings.importApiOff") }}
						</v-alert>
					</v-card>
				</template>

				<template v-else>
					<v-card class="pa-5 mb-4">
						<h2 class="text-title-medium font-weight-bold mb-2">{{ $t("board.settings.exportTitle") }}</h2>
						<p class="text-body-medium mb-4">{{ $t("board.settings.exportText") }}</p>
						<div class="d-flex flex-wrap ga-2">
							<v-btn
								variant="tonal"
								color="primary"
								prepend-icon="mdi-download"
								:loading="exporting"
								@click="exportResults"
								>{{ $t("board.settings.exportResults") }}</v-btn
							>
							<v-btn variant="tonal" color="primary" prepend-icon="mdi-download" @click="exportSettings">{{
								$t("board.settings.export")
							}}</v-btn>
							<v-btn variant="tonal" color="primary" prepend-icon="mdi-upload" @click="importInput?.click()">{{
								$t("board.settings.import")
							}}</v-btn>
							<input ref="importInput" type="file" accept="application/json,.json" hidden @change="importSettings" />
						</div>
						<p class="text-body-medium text-medium-emphasis mt-3">{{ $t("board.settings.importNote") }}</p>
					</v-card>
					<!-- Wiping everything cannot be undone, so it stands apart. -->
					<section class="voxa-danger">
						<h2 class="text-title-medium font-weight-bold mb-1">{{ $t("board.settings.wipe") }}</h2>
						<p class="mb-3">{{ $t("board.settings.dataText") }}</p>
						<v-btn
							color="error"
							variant="outlined"
							prepend-icon="mdi-delete-forever-outline"
							@click="wipeDialog = true"
							>{{ $t("board.settings.wipe") }}</v-btn
						>
					</section>
				</template>
			</div>
		</div>

		<confirm-dialog
			v-model="wipeDialog"
			:title="$t('board.settings.wipe')"
			:text="$t('board.settings.wipeText')"
			:confirm="$t('board.settings.wipe')"
			:disabled="wipeWord.trim() !== $t('board.settings.wipeWord')"
			@confirm="wipe">
			<v-card-text class="pt-0"
				><v-text-field v-model="wipeWord" :label="$t('board.settings.wipeLabel')"
			/></v-card-text>
		</confirm-dialog>
		<v-snackbar v-model="snackbar" timeout="4000">{{ snackbarText }}</v-snackbar>
	</template>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from "vue"
import { useI18n } from "vue-i18n"
import ConfirmDialog from "@/components/ConfirmDialog.vue"
import { MinorVoting, type ClubSettingsModel, type ClubSettingsRequest } from "@/logic/api"
import { normalizeApiError } from "@/logic/ApiError"
import { defaultLocale, languageName, supportedLocales } from "@/plugins/i18n"
import { brandColors, contrast } from "@/services/theme"
import { API_URL } from "@/services/apiUrl"
import { useApi } from "@/services/useApi"
import { useAsyncAction } from "@/services/useAsyncAction"
import { useLoader } from "@/services/useLoader"
import { useClubStore } from "@/store/ClubStore"

const api = useApi()
const club = useClubStore()
const { t } = useI18n()
const loader = useLoader(async () => (await api.admin.adminClubList()).data)
const settings = computed(() => loader.data.value)
const save = useAsyncAction<ClubSettingsModel>()
const logoAction = useAsyncAction<ClubSettingsModel>()
/** The logo is saved on its own, at once, so it is kept apart from the form's unsaved changes. */
const logoUrl = ref<string | null>(null)
const logoSrc = computed(() => (logoUrl.value ? `${API_URL}${logoUrl.value}` : null))
const logoInput = ref<HTMLInputElement>()
const importInput = ref<HTMLInputElement>()
const wipeDialog = ref(false)
const wipeWord = ref("")
const exporting = ref(false)
const snackbar = ref(false)
const snackbarText = ref("")
type Section = "club" | "mail" | "rules" | "members" | "data"
const section = ref<Section>("club")
const sections = computed<{ key: Section; label: string }[]>(() => [
	{ key: "club", label: t("board.settings.sectionClub") },
	{ key: "mail", label: t("board.settings.mail") },
	{ key: "rules", label: t("board.settings.rules") },
	{ key: "members", label: t("board.settings.members") },
	{ key: "data", label: t("board.settings.data") },
])

const form = reactive<ClubSettingsRequest>({
	clubName: "",
	contactEmail: null,
	language: defaultLocale,
	primaryColor: "#1F2A44",
	secondaryColor: "#4FB3D9",
	headingFont: "Montserrat",
	bodyFont: "Open Sans",
	mailFromName: "",
	mailFromAddress: null,
	mailReplyTo: null,
	advanceVotingMaxDays: 30,
	advanceVotingArticle: null,
	minorVoting: MinorVoting.Guardian,
	adultAge: 18,
})

const languages = supportedLocales.map((locale) => ({ title: languageName(locale), value: locale }))
const minorOptions = computed(() => [
	{ title: t("board.settings.minorGuardian"), value: MinorVoting.Guardian },
	{ title: t("board.settings.minorSelf"), value: MinorVoting.Self },
	{ title: t("board.settings.minorNone"), value: MinorVoting.None },
])
const lowContrast = computed(
	() => /^#[0-9A-Fa-f]{6}$/.test(form.primaryColor) && contrast(form.primaryColor, "#FFFFFF") < 4.5
)
// The colours the app derives from the club's two colours, so the preview shows what members will see.
const preview = computed(() => {
	const hex = /^#[0-9A-Fa-f]{6}$/
	return brandColors(
		hex.test(form.primaryColor) ? form.primaryColor : "#1F2A44",
		hex.test(form.secondaryColor) ? form.secondaryColor : "#4FB3D9"
	).light
})

onMounted(() => void loader.load())
watch(settings, (value) => {
	if (value) {
		fill(value)
		logoUrl.value = value.logoUrl
	}
})

function fill(value: Partial<ClubSettingsRequest>): void {
	for (const key of Object.keys(form) as (keyof ClubSettingsRequest)[]) {
		if (key in value) (form as Record<string, unknown>)[key] = value[key] ?? null
	}
}

function notify(text: string): void {
	snackbarText.value = text
	snackbar.value = true
}

function clean(): ClubSettingsRequest {
	const empty = (v: string | null | undefined): string | null => (v && v.trim() ? v.trim() : null)
	return {
		...form,
		contactEmail: empty(form.contactEmail),
		mailFromAddress: empty(form.mailFromAddress),
		mailReplyTo: empty(form.mailReplyTo),
		advanceVotingArticle: empty(form.advanceVotingArticle),
		mailFromName: form.mailFromName || form.clubName,
	}
}

async function submit(): Promise<void> {
	const saved = await save.run(async () => (await api.admin.adminClubUpdate(clean())).data)
	if (saved) {
		loader.data.value = saved
		await club.load()
		notify(t("common.saved"))
	}
}

async function changeLogo(action: () => Promise<ClubSettingsModel>): Promise<void> {
	const saved = await logoAction.run(action)
	if (saved) {
		logoUrl.value = saved.logoUrl
		// The app's header shows the logo through the brand.
		await club.load()
		notify(t("common.saved"))
	} else if (logoAction.error.value) {
		notify(t(logoAction.error.value.messageKey))
	}
}

async function uploadLogo(event: Event): Promise<void> {
	const input = event.target as HTMLInputElement
	const file = input.files?.[0]
	input.value = ""
	if (!file) return
	if (file.size > 700_000) return notify(t("board.settings.logoTooBig"))
	await changeLogo(async () => (await api.admin.adminClubLogoUpdate({ file })).data)
}

async function removeLogo(): Promise<void> {
	await changeLogo(async () => (await api.admin.adminClubLogoDelete()).data)
}

function download(name: string, content: string): void {
	const url = URL.createObjectURL(new Blob([content], { type: "application/json" }))
	const link = document.createElement("a")
	link.href = url
	link.download = name
	link.click()
	URL.revokeObjectURL(url)
}

function exportSettings(): void {
	download("voxa-club.json", JSON.stringify(clean(), null, 2))
}

async function importSettings(event: Event): Promise<void> {
	const input = event.target as HTMLInputElement
	const file = input.files?.[0]
	input.value = ""
	if (!file) return
	try {
		fill(JSON.parse(await file.text()) as Partial<ClubSettingsRequest>)
		notify(t("board.settings.imported"))
	} catch {
		notify(t("board.settings.importFailed"))
	}
}

async function exportResults(): Promise<void> {
	exporting.value = true
	try {
		const data = (await api.admin.adminDataExportList()).data
		download(`voxa-uitslagen-${new Date().toISOString().slice(0, 10)}.json`, JSON.stringify(data, null, 2))
	} catch (error) {
		notify(t(normalizeApiError(error).messageKey))
	} finally {
		exporting.value = false
	}
}

async function wipe(): Promise<void> {
	try {
		await api.admin.adminDataWipeCreate({ confirm: wipeWord.value })
		wipeWord.value = ""
		notify(t("board.settings.wiped"))
	} catch (error) {
		notify(t(normalizeApiError(error).messageKey))
	}
}
</script>

<style>
@layer app {
	.voxa-settings {
		display: flex;
		flex-wrap: wrap;
		gap: 24px;
		align-items: flex-start;
	}

	.voxa-settings__nav {
		display: flex;
		flex: 1 1 200px;
		flex-direction: column;
		gap: 4px;
	}

	.voxa-settings__link {
		justify-content: flex-start;
	}

	.voxa-settings__main {
		flex: 999 1 560px;
		min-width: 0;
	}

	/* House style beside its preview, so a change shows right away. */
	.voxa-settings__pair {
		display: grid;
		grid-template-columns: minmax(0, 7fr) minmax(0, 5fr);
		gap: 24px;
	}

	@media (max-width: 959px) {
		.voxa-settings__nav {
			flex-direction: row;
			flex-wrap: wrap;
			flex-basis: 100%;
		}

		.voxa-settings__pair {
			grid-template-columns: minmax(0, 1fr);
		}
	}
}
</style>
