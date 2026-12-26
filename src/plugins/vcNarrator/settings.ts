/*
 * Vencord, a Discord client mod
 * Copyright (c) 2025 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { definePluginSettings } from "@api/Settings";
import { Logger } from "@utils/Logger";
import { OptionType } from "@utils/types";

import { VoiceSettingSection } from "./VoiceSetting";

export const getDefaultVoice = () => window.speechSynthesis?.getVoices().find(v => v.default);

export function getCurrentVoice(voices = window.speechSynthesis?.getVoices()) {
    if (!voices) return undefined;

    if (settings.store.voice) {
        const voice = voices.find(v => v.voiceURI === settings.store.voice);
        if (voice) return voice;

        new Logger("VcNarrator").error(`Voice "${settings.store.voice}" not found. Resetting to default.`);
    }

    const voice = voices.find(v => v.default);
    settings.store.voice = voice?.voiceURI;
    return voice;
}

export const settings = definePluginSettings({
    voice: {
        type: OptionType.COMPONENT,
        component: VoiceSettingSection,
        get default() {
            return getDefaultVoice()?.voiceURI;
        }
    },
    volume: {
        type: OptionType.SLIDER,
        displayName: "Ses Düzeyi",
        description: "Anlatıcı Ses Düzeyi",
        default: 1,
        markers: [0, 0.25, 0.5, 0.75, 1],
        stickToMarkers: false
    },
    rate: {
        type: OptionType.SLIDER,
        displayName: "Hız",
        description: "Anlatıcı Hızı",
        default: 1,
        markers: [0.1, 0.5, 1, 2, 5, 10],
        stickToMarkers: false
    },
    sayOwnName: {
        description: "Kendi adını söyle",
        type: OptionType.BOOLEAN,
        displayName: "Kendi Adını Söyle",
        default: false
    },
    latinOnly: {
        description: "İsimleri söylemeden önce Latin olmayan karakterleri çıkar",
        type: OptionType.BOOLEAN,
        displayName: "Yalnızca Latin Karakterler",
        default: false
    },
    joinMessage: {
        type: OptionType.STRING,
        displayName: "Katılma Mesajı",
        description: "Katılma Mesajı",
        default: "{{USER}} katıldı"
    },
    leaveMessage: {
        type: OptionType.STRING,
        displayName: "Ayrılma Mesajı",
        description: "Ayrılma Mesajı",
        default: "{{USER}} ayrıldı"
    },
    moveMessage: {
        type: OptionType.STRING,
        displayName: "Taşınma Mesajı",
        description: "Taşınma Mesajı",
        default: "{{USER}}, {{CHANNEL}} kanalına geçti"
    },
    muteMessage: {
        type: OptionType.STRING,
        displayName: "Sessize Alma Mesajı",
        description: "Sessize Alma Mesajı (şimdilik yalnızca kendiniz)",
        default: "{{USER}} sessize alındı"
    },
    unmuteMessage: {
        type: OptionType.STRING,
        displayName: "Sesi Açma Mesajı",
        description: "Sesi Açma Mesajı (şimdilik yalnızca kendiniz)",
        default: "{{USER}} sessizden çıkarıldı"
    },
    deafenMessage: {
        type: OptionType.STRING,
        displayName: "Sağırlaştırma Mesajı",
        description: "Sağırlaştırma Mesajı (şimdilik yalnızca kendiniz)",
        default: "{{USER}} sağırlaştırıldı"
    },
    undeafenMessage: {
        type: OptionType.STRING,
        displayName: "Sağırlaştırmayı Kaldırma Mesajı",
        description: "Sağırlaştırmayı Kaldırma Mesajı (şimdilik yalnızca kendiniz)",
        default: "{{USER}} sağırlaştırması kaldırıldı"
    }
});
