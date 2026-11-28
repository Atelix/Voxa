<template>
	<v-app>
		<v-banner v-if="outdated" color="warning" icon="mdi-update" lines="one" sticky class="voxa-no-print">
			<v-banner-text>{{ $t("app.versionMismatch") }}</v-banner-text>
			<template #actions>
				<v-btn variant="text" @click="reload">{{ $t("app.reload") }}</v-btn>
			</template>
		</v-banner>
		<router-view />
	</v-app>
</template>

<script setup lang="ts">
import { computed, onMounted, watchEffect } from "vue"
import { useTheme } from "vuetify"
import { resolveLocale, setLocale } from "@/plugins/i18n"
import { APP_VERSION, apiVersion, versionsDiffer } from "@/services/appVersion"
import { brandColors } from "@/services/theme"
import { useClubStore } from "@/store/ClubStore"
import { usePreferencesStore } from "@/store/PreferencesStore"

const preferences = usePreferencesStore()
const club = useClubStore()
const theme = useTheme()

onMounted(() => void club.load())

watchEffect(() => {
	void theme.change(preferences.theme === "system" ? "light" : preferences.theme)
})

// The person's choice, else the device's language, else the club's.
watchEffect(() => {
	setLocale(resolveLocale(preferences.language, navigator.languages, club.brand.language))
})

// The club's brand drives the theme: the colours derived from its two brand colours, fonts and the page title.
watchEffect(() => {
	const brand = club.brand
	const colors = brandColors(brand.primaryColor, brand.secondaryColor)
	const light = theme.themes.value.light
	if (light) Object.assign(light.colors, colors.light)
	const dark = theme.themes.value.dark
	if (dark) Object.assign(dark.colors, colors.dark)
	const root = document.documentElement.style
	root.setProperty("--voxa-heading-font", `"${brand.headingFont}"`)
	root.setProperty("--voxa-body-font", `"${brand.bodyFont}"`)
	// Vuetify's type scale (text-body-medium, text-title-large, text-headline-small) reads these.
	root.setProperty("--v-font-body", `"${brand.bodyFont}", system-ui, sans-serif`)
	root.setProperty("--v-font-heading", `"${brand.headingFont}", system-ui, sans-serif`)
	document.title = brand.clubName === "Voxa" ? "Voxa" : `${brand.clubName} · Voxa`
})

const outdated = computed(() => versionsDiffer(APP_VERSION, apiVersion.value))

function reload(): void {
	window.location.reload()
}
</script>
