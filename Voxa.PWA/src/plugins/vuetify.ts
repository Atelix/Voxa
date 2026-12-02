/**
 * plugins/vuetify.ts
 *
 * The theme and component defaults: change the brand here, not per component (see the material-design skill).
 * Framework documentation: https://vuetifyjs.com
 */
import "@mdi/font/css/materialdesignicons.css"
import "vuetify/styles"
import "@/styles/main.css"
import "@/styles/glass.css"
import "./fonts"

import { createVuetify } from "vuetify"
import { createVueI18nAdapter } from "vuetify/locale/adapters/vue-i18n"
import { useI18n } from "vue-i18n"
import { i18n } from "./i18n"

export default createVuetify({
	// Vuetify's own texts ("Items per page", "Clear") follow the app language.
	locale: { adapter: createVueI18nAdapter({ i18n, useI18n }) },
	// One button and one card language (see the material-design skill): filled primary for the main action,
	// tonal for secondary actions, text for low emphasis; cards are flat with a thin outline.
	defaults: {
		VBtn: { rounded: "lg" },
		VCard: { variant: "flat", border: true },
		VChip: { variant: "tonal" },
		VAlert: { variant: "tonal" },
		VTextField: { variant: "outlined", density: "comfortable" },
		VTextarea: { variant: "outlined", density: "comfortable" },
		VSelect: { variant: "outlined", density: "comfortable" },
	},
	theme: {
		defaultTheme: "light",
		themes: {
			// The brand colours (primary, its container, accent and the tinted background) are derived from the
			// club's two colours at start-up (App.vue, services/theme.ts brandColors); these are the defaults.
			light: {
				dark: false,
				colors: {
					primary: "#1F2A44",
					"primary-container": "#E0E2E7",
					"on-primary-container": "#1F2A44",
					secondary: "#4FB3D9",
					accent: "#4FB3D9",
					background: "#F7F8F9",
					surface: "#FFFFFF",
					// Status colours, dark enough to use as text on white (4.5:1).
					success: "#1B7A4B",
					error: "#B3261E",
					warning: "#9A5B00",
					info: "#2D5B9A",
				},
				variables: {
					// Vuetify's 0.6 is below 4.5:1 for secondary text on white; 0.7 keeps it readable.
					"medium-emphasis-opacity": 0.7,
				},
			},
			dark: {
				dark: true,
				colors: {
					primary: "#4FB3D9",
					"primary-container": "#2A3A4B",
					"on-primary-container": "#D7E6F2",
					secondary: "#4FB3D9",
					accent: "#4FB3D9",
					background: "#111318",
					surface: "#1C1F26",
					success: "#6FD3A0",
					error: "#F2B8B5",
					warning: "#F0B65B",
					info: "#9EC3F0",
				},
			},
		},
	},
})
