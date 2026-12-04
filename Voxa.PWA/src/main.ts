/**
 * main.ts
 *
 * Bootstraps Vuetify and the other plugins, then mounts the app.
 */
import App from "./App.vue"

import { createApp } from "vue"
import { registerPlugins } from "@/plugins"
import { installErrorReporting } from "@/plugins/errorReporting"
import router from "@/router"

const app = createApp(App)

registerPlugins(app)
installErrorReporting(app, router)

app.mount("#app")
