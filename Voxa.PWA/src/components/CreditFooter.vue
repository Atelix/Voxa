<template>
	<footer class="voxa-credit voxa-no-print text-body-small text-medium-emphasis">
		<span class="voxa-credit__group">
			<a :href="sourceUrl" target="_blank" rel="noopener" class="voxa-credit__link">
				<v-icon icon="mdi-github" size="16" />
				<span>{{ $t("app.credit.source") }}</span>
			</a>
			<span aria-hidden="true">·</span>
			<a
				v-if="versionUrl"
				:href="versionUrl"
				target="_blank"
				rel="noopener"
				class="voxa-credit__link"
				:aria-label="$t('app.credit.version', { version })">
				<span>v{{ version }}</span>
			</a>
			<span v-else>{{ version }}</span>
		</span>
		<span class="voxa-credit__separator" aria-hidden="true">·</span>
		<a :href="atelixUrl" target="_blank" rel="noopener" class="voxa-credit__link" :aria-label="$t('app.credit.madeBy')">
			<span aria-hidden="true">{{ $t("app.credit.by") }}</span>
			<!-- The Atelix wordmark from atelix.dev, in the text colour so it stays quiet in light and dark. -->
			<svg viewBox="0 0 508 112" class="voxa-credit__wordmark" aria-hidden="true" focusable="false">
				<path
					fill="currentColor"
					d="M46 0 L92 112 L77 112 L46 36.5 L15 112 L0 112ZM108 0 L184 0 L184 14 L108 14ZM139 0 L153 0 L153 112 L139 112ZM212 0 L226 0 L226 112 L212 112ZM212 0 L274 0 L274 14 L212 14ZM212 49 L266 49 L266 63 L212 63ZM212 98 L274 98 L274 112 L212 112ZM302 0 L316 0 L316 112 L302 112ZM302 98 L362 98 L362 112 L302 112ZM384 0 L398 0 L398 112 L384 112ZM424 0 L439 0 L508 112 L493 112ZM493 0 L508 0 L439 112 L424 112Z" />
			</svg>
		</a>
	</footer>
</template>

<script setup lang="ts">
import { APP_VERSION, releaseUrl } from "@/services/appVersion"

/**
 * A quiet credit at the end of the voter and board screens: where the source code lives, which release is running and
 * who made Voxa. Not on the hall screen, which is projected in the meeting.
 */
const version = APP_VERSION
const versionUrl = releaseUrl(APP_VERSION)
const sourceUrl = "https://github.com/Atelix/voxa"
const atelixUrl = "https://atelix.dev"
</script>

<style>
@layer app {
	.voxa-credit {
		display: flex;
		flex-wrap: wrap;
		align-items: center;
		justify-content: center;
		gap: 4px 10px;
		padding: 24px 16px calc(16px + env(safe-area-inset-bottom, 0px));
	}

	.voxa-credit__group {
		display: inline-flex;
		flex-wrap: wrap;
		align-items: center;
		justify-content: center;
		gap: 4px 10px;
	}

	/* On a phone the two parts sit on their own lines, without a separator left hanging at the end of the first. */
	@media (max-width: 599.98px) {
		.voxa-credit {
			flex-direction: column;
		}

		.voxa-credit__separator {
			display: none;
		}
	}

	.voxa-credit__link {
		display: inline-flex;
		align-items: center;
		gap: 6px;
		min-height: 32px;
		color: inherit;
		text-decoration: none;
		border-radius: 4px;
	}

	.voxa-credit__link:hover,
	.voxa-credit__link:focus-visible {
		color: rgb(var(--v-theme-on-surface));
	}

	.voxa-credit__link:hover span {
		text-decoration: underline;
	}

	.voxa-credit__wordmark {
		display: block;
		height: 9px;
		width: auto;
		aspect-ratio: 508 / 112;
	}
}
</style>
