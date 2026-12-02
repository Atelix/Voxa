<template>
	<v-app-bar flat color="primary" height="72" class="voxa-bar">
		<div class="d-flex align-center ga-3 px-4 w-100" style="max-width: 640px; margin: 0 auto">
			<router-link
				:to="{ name: voter.session ? 'items' : 'start' }"
				class="d-flex align-center voxa-patch"
				:aria-label="$t('voter.home')">
				<club-logo height="32px" />
			</router-link>
			<div class="d-flex flex-column" style="min-width: 0">
				<span class="voxa-heading text-title-large text-truncate">
					{{ voter.session?.meetingName ?? $t("voter.title") }}
				</span>
				<span class="text-body-small text-truncate" style="opacity: 0.85">
					{{ codeLine }}
				</span>
			</div>
			<v-spacer />
			<language-menu size="small" />
			<v-btn v-if="voter.signedIn" variant="text" size="small" @click="signOut">{{ $t("voter.signOut") }}</v-btn>
		</div>
	</v-app-bar>
	<v-main>
		<div style="max-width: 640px; margin: 0 auto" class="pt-2 pb-8">
			<router-view />
		</div>
		<credit-footer />
	</v-main>
</template>

<script setup lang="ts">
import { computed } from "vue"
import { useI18n } from "vue-i18n"
import { useRouter } from "vue-router"
import ClubLogo from "@/components/ClubLogo.vue"
import CreditFooter from "@/components/CreditFooter.vue"
import LanguageMenu from "@/components/LanguageMenu.vue"
import { maskCode } from "@/services/votingCode"
import { useClubStore } from "@/store/ClubStore"
import { useVoterStore } from "@/store/VoterStore"

const club = useClubStore()
const voter = useVoterStore()
const router = useRouter()
const { t } = useI18n()

const codeLine = computed(() => {
	const [first] = voter.codes
	if (!first) return club.brand.clubName
	if (voter.codes.length > 1) return t("voter.codesShown", { n: voter.codes.length })
	return t("voter.codeShown", { code: maskCode(first) })
})

function signOut(): void {
	voter.signOut()
	void router.push({ name: "start" })
}
</script>
