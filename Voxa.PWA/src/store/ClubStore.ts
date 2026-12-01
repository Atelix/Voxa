import { defineStore } from "pinia"
import { computed, ref } from "vue"
import type { ClubBrandModel } from "@/logic/api"
import { API_URL } from "@/services/apiUrl"
import { useApi } from "@/services/useApi"

/** Shown until the club's own brand arrives (and if it cannot be loaded). Matches ClubSettingsStore.Defaults. */
export const DEFAULT_BRAND: ClubBrandModel = {
	clubName: "Voxa",
	contactEmail: null,
	language: "nl",
	primaryColor: "#1F2A44",
	secondaryColor: "#4FB3D9",
	headingFont: "Montserrat",
	bodyFont: "Open Sans",
	logoUrl: null,
}

/** The club's name and brand. The app's colours and fonts follow it (see App.vue). */
export const useClubStore = defineStore("club", () => {
	const brand = ref<ClubBrandModel>(DEFAULT_BRAND)
	const loaded = ref(false)
	/** The logo's image address. It changes with every new logo, so the browser keeps the image in between. */
	const logoSrc = computed(() => (brand.value.logoUrl ? `${API_URL}${brand.value.logoUrl}` : null))

	async function load(): Promise<void> {
		try {
			brand.value = (await useApi().club.clubList()).data
		} catch {
			// The app still works in its neutral colours.
		} finally {
			loaded.value = true
		}
	}

	return { brand, loaded, logoSrc, load }
})
