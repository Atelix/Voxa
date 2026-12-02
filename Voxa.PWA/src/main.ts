/**
 * main.ts
 *
 * Bootstraps Vuetify and the other plugins, then mounts the app.
 */
import App from "./App.vue"

import { createApp } from "vue"
import { registerPlugins } from "@/plugins"
import { applyLook } from "@/services/look"

applyLook()

const app = createApp(App)

registerPlugins(app)

app.mount("#app")
