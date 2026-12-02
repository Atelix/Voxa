<template>
	<v-app-bar flat color="primary" class="voxa-no-print voxa-bar">
		<div class="d-flex align-center ga-3 px-4 w-100">
			<router-link :to="{ name: 'meetings' }" class="d-flex align-center voxa-patch"
				><club-logo height="36px"
			/></router-link>
			<span class="voxa-heading d-none d-sm-inline" style="font-size: 1.1rem">{{ $t("board.title") }}</span>
			<v-spacer />
			<template v-if="!smAndDown">
				<v-btn variant="text" :to="{ name: 'meetings' }" exact>{{ $t("board.nav.meetings") }}</v-btn>
				<v-btn variant="text" :to="{ name: 'settings' }">{{ $t("board.nav.settings") }}</v-btn>
				<v-btn v-if="board.trialMode" variant="text" :to="{ name: 'outbox' }">{{ $t("board.nav.outbox") }}</v-btn>
			</template>
			<language-menu />
			<v-btn icon="mdi-logout" variant="text" :aria-label="$t('board.nav.signOut')" @click="signOut" />
		</div>
	</v-app-bar>
	<v-main>
		<v-alert
			v-if="board.trialMode"
			color="primary"
			icon="mdi-flask-outline"
			density="compact"
			rounded="0"
			class="voxa-no-print text-body-medium"
			>{{ $t("board.trialBanner") }}</v-alert
		>
		<v-container max-width="1100" class="py-6">
			<router-view />
		</v-container>
		<credit-footer />
	</v-main>
	<!-- On a phone the sections move to a bottom bar, within thumb reach. -->
	<v-bottom-navigation v-if="smAndDown" grow color="primary" class="voxa-no-print">
		<v-btn :to="{ name: 'meetings' }" exact>
			<v-icon icon="mdi-calendar-blank-outline" />
			<span>{{ $t("board.nav.meetings") }}</span>
		</v-btn>
		<v-btn :to="{ name: 'settings' }">
			<v-icon icon="mdi-cog-outline" />
			<span>{{ $t("board.nav.settings") }}</span>
		</v-btn>
		<v-btn v-if="board.trialMode" :to="{ name: 'outbox' }">
			<v-icon icon="mdi-email-outline" />
			<span>{{ $t("board.nav.outbox") }}</span>
		</v-btn>
	</v-bottom-navigation>
</template>

<script setup lang="ts">
import { useRouter } from "vue-router"
import { useDisplay } from "vuetify"
import ClubLogo from "@/components/ClubLogo.vue"
import CreditFooter from "@/components/CreditFooter.vue"
import LanguageMenu from "@/components/LanguageMenu.vue"
import { useBoardStore } from "@/store/BoardStore"

const board = useBoardStore()
const { smAndDown } = useDisplay()
const router = useRouter()

async function signOut(): Promise<void> {
	await board.signOut()
	await router.replace({ name: "board-login" })
}
</script>
