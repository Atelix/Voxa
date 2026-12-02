<template>
	<!-- Out of sight on screen; printReceipt() measures it there and prints only this. -->
	<div ref="root" class="voxa-receipt" :class="`voxa-receipt--${width}`" aria-hidden="true">
		<div class="voxa-receipt__club">{{ clubName }}</div>
		<div class="voxa-heading voxa-receipt__meeting">{{ meeting.name }}</div>
		<div>{{ formatDateTime(meeting.startsAt) }}</div>

		<div class="voxa-receipt__rule" />
		<template v-for="slip in codes" :key="slip.code">
			<div class="voxa-receipt__label">{{ $t("board.receipt.codeFor", { name: slip.name }) }}</div>
			<div class="voxa-heading voxa-receipt__code">{{ slip.code }}</div>
		</template>
		<qr-code :value="link" :size="240" class="voxa-receipt__qr" />
		<div class="voxa-receipt__help">{{ $t(codes.length > 1 ? "board.receipt.scanMany" : "board.receipt.scan") }}</div>
		<div class="voxa-receipt__help">
			{{ $t(codes.length > 1 ? "board.receipt.orGoMany" : "board.receipt.orGo", { host }) }}
		</div>

		<template v-if="items.length">
			<div class="voxa-receipt__rule" />
			<div class="voxa-receipt__label">{{ $t("board.receipt.items") }}</div>
			<ol class="voxa-receipt__items">
				<li v-for="item in items" :key="item.position">
					<span class="voxa-receipt__n">{{ item.position }}</span>
					<span>{{ item.title }}</span>
				</li>
			</ol>
		</template>
	</div>
</template>

<script setup lang="ts">
import { ref } from "vue"
import QrCode from "@/components/QrCode.vue"
import { formatDateTime } from "@/services/format"
import type { ReceiptWidth, SlipCode } from "@/services/receipt"

defineProps<{
	width: ReceiptWidth
	clubName: string
	meeting: { name: string; startsAt: string }
	codes: readonly SlipCode[]
	link: string
	host: string
	items: readonly { position: number; title: string }[]
}>()

const root = ref<HTMLElement | null>(null)
defineExpose({ root })
</script>

<style>
@layer app {
	/*
	 * A voting slip for a till-receipt printer: black on white, the code and QR in the middle, the agenda under it.
	 * The slip is as wide as the roll with the unprintable edge as padding, so @page needs no margins.
	 */
	.voxa-receipt {
		position: fixed;
		top: 0;
		left: -10000px;
		box-sizing: border-box;
		padding: 3mm 4mm 8mm;
		background: #fff;
		color: #000;
		font-size: 9.5pt;
		line-height: 1.3;
		text-align: center;
		overflow-wrap: anywhere;
	}

	.voxa-receipt--receipt80 {
		width: 80mm;
	}

	.voxa-receipt--receipt58 {
		width: 58mm;
		padding-inline: 5mm;
		font-size: 8.5pt;
	}

	.voxa-receipt__club {
		font-size: 0.85em;
		font-weight: 700;
		letter-spacing: 0.08em;
		text-transform: uppercase;
	}

	.voxa-receipt__meeting {
		font-size: 1.35em;
		margin: 1mm 0;
	}

	.voxa-receipt__rule {
		border-top: 1px dashed #000;
		margin: 3mm 0;
	}

	.voxa-receipt__label {
		font-weight: 700;
	}

	.voxa-receipt__code {
		font-size: 1.8em;
		letter-spacing: 0.08em;
		margin: 1mm 0 2mm;
		white-space: nowrap;
	}

	.voxa-receipt--receipt58 .voxa-receipt__code {
		font-size: 1.55em;
		letter-spacing: 0.06em;
	}

	.voxa-receipt__qr {
		width: 42mm;
		height: 42mm;
		margin: 0 auto 2mm;
	}

	.voxa-receipt--receipt58 .voxa-receipt__qr {
		width: 36mm;
		height: 36mm;
	}

	.voxa-receipt__help {
		font-size: 0.9em;
	}

	.voxa-receipt__items {
		list-style: none;
		margin: 1mm 0 0;
		padding: 0;
		text-align: start;
	}

	.voxa-receipt__items li {
		display: grid;
		grid-template-columns: 1.6em minmax(0, 1fr);
		padding: 0.6mm 0;
	}

	.voxa-receipt__n {
		font-weight: 700;
	}

	@media print {
		body:not(.voxa-print-receipt) .voxa-receipt {
			display: none;
		}

		/* Only the slip goes to the receipt printer. */
		html:has(body.voxa-print-receipt),
		body.voxa-print-receipt {
			background: #fff !important;
		}

		/* The open dialog pins the page at its scroll position; the slip starts at the top of the paper. */
		html:has(body.voxa-print-receipt) {
			position: static !important;
			inset: auto !important;
			overflow: visible !important;
		}

		body.voxa-print-receipt > :not(.voxa-receipt) {
			display: none !important;
		}

		body.voxa-print-receipt .voxa-receipt {
			position: static;
			left: auto;
		}
	}
}
</style>
