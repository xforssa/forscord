/*
 * Vencord, a Discord client mod
 * Copyright (c) 2023 Vendicated, ant0n, FieryFlames and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { definePluginSettings } from "@api/Settings";
import { Devs } from "@utils/constants";
import definePlugin, { OptionType } from "@utils/types";
import { EmojiIntention } from "@vencord/discord-types/enums";
import { UserStore } from "@webpack/common";

export const settings = definePluginSettings({
    superReactByDefault: {
        type: OptionType.BOOLEAN,
        displayName: "Varsayılan Olarak Süper Tepki",
        description: "Tepki seçici varsayılan olarak Süper Tepkileri kullanır",
        default: true,
    },
    unlimitedSuperReactionPlaying: {
        type: OptionType.BOOLEAN,
        displayName: "Sınırsız Süper Tepki Oynatma",
        description: "Aynı anda oynatılan Süper Tepkiler üzerindeki sınırı kaldır",
        default: false,
    },

    superReactionPlayingLimit: {
        description: "Aynı anda oynatılacak en fazla Süper Tepki sayısı. Süper Tepkilerin oynatılmasını kapatmak için 0 girin",
        type: OptionType.SLIDER,
        displayName: "Süper Tepki Oynatma Sınırı",
        default: 20,
        markers: [0, 5, 10, 20, 40, 60, 80, 100],
        stickToMarkers: true,
    },
}, {
    superReactionPlayingLimit: {
        disabled() { return this.store.unlimitedSuperReactionPlaying; },
    }
});

export default definePlugin({
    name: "SuperReactionTweaks",
    description: "Aynı anda oynatılan Süper Tepkilerin sınırını özelleştirin ve varsayılan olarak süper tepki verin",
    tags: ["Reactions", "Emotes"],
    authors: [Devs.FieryFlames, Devs.ant0n],
    patches: [
        {
            find: ",BURST_REACTION_EFFECT_PLAY",
            replacement: [
                {
                    // if (inlinedCalculatePlayingCount(a,b) >= limit) return;
                    match: /(BURST_REACTION_EFFECT_PLAY:(?:\i=>|function\(\i\)){.+?if\()(\(?(?:function)?\(\i,\i\)(?:=>)?{.+?\(\i,\i\))>=5+?(?=\))/,
                    replace: (_, rest, playingCount) => `${rest}!$self.shouldPlayBurstReaction(${playingCount})`
                }
            ]
        },
        {
            find: ".EMOJI_PICKER_CONSTANTS_EMOJI_CONTAINER_PADDING_HORIZONTAL)",
            replacement: {
                match: /(\[(\i),\i\]=\i\.useState\()!1(?=.+?isBurstReaction:\2)/,
                replace: `$1arguments[0]?.pickerIntention===${EmojiIntention.REACTION}&&$self.shouldSuperReactByDefault`
            }
        }
    ],
    settings,

    shouldPlayBurstReaction(playingCount: number) {
        if (settings.store.unlimitedSuperReactionPlaying) return true;
        if (settings.store.superReactionPlayingLimit > playingCount) return true;
        return false;
    },

    get shouldSuperReactByDefault() {
        return settings.store.superReactByDefault && UserStore.getCurrentUser().premiumType != null;
    }
});
