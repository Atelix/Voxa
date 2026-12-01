// public/service-worker.js
// The app no longer uses a service worker. Browsers that installed one from an earlier release fetch this file when
// they check for an update; it then removes itself, without reloading any open page.

self.addEventListener("install", () => {
	self.skipWaiting()
})

self.addEventListener("activate", (event) => {
	event.waitUntil(self.registration.unregister())
})
