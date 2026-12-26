/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { definePluginSettings, SettingsStore } from "@api/Settings";
import { Devs } from "@utils/constants";
import definePlugin, { OptionType } from "@utils/types";

const settings = definePluginSettings({
    fixBlockedEmbeds: {
        type: OptionType.BOOLEAN,
        displayName: "Engellenen Gömmeleri Düzelt",
        description: "Örneğin UMG tarafından Discord'da gösterilmesi engellenen videoları geri getir",
        default: true,
        restartNeeded: true
    },
    blockAds: {
        type: OptionType.BOOLEAN,
        displayName: "Reklamları Engelle",
        description: "YouTube gömmelerinde ve WatchTogether'da reklamları engeller. YouTube'un reklam karşıtı önlemleri nedeniyle videonun yüklenmesi birkaç saniye sürebilir",
        default: true,
        restartNeeded: true
    }
});

const { plugins } = SettingsStore.plain;
const { BetterYouTubeEmbeds, FixYoutubeEmbeds, YoutubeAdblock } = plugins;
if (!BetterYouTubeEmbeds && (FixYoutubeEmbeds?.enabled || YoutubeAdblock?.enabled)) {
    plugins.BetterYouTubeEmbeds = { enabled: true };
    SettingsStore.markAsChanged();
}

export default definePlugin({
    name: "BetterYouTubeEmbeds",
    description: "Reklamları engelle ve UMG engellerini aş",
    tags: ["Media", "Utility"],
    searchTerms: ["YoutubeAdblock", "FixYoutubeEmbeds"],
    authors: [Devs.coolelectronics, Devs.ImLvna, Devs.Ven],
    requiresRestart: true,
    settings
});
