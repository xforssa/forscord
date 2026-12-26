/*
 * Vencord, a Discord client mod
 * Copyright (c) 2023 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { definePluginSettings } from "@api/Settings";
import { Devs } from "@utils/constants";
import definePlugin, { makeRange, OptionType } from "@utils/types";

const settings = definePluginSettings({
    volume: {
        type: OptionType.SLIDER,
        displayName: "Ses Düzeyi",
        description: "Spotify gömmeleri için ayarlanacak ses düzeyi (%). %10'un üzerindeki her değer çok ama çok yüksek sesli",
        markers: makeRange(0, 100, 10),
        stickToMarkers: false,
        default: 10
    }
});

// The entire code of this plugin can be found in ipcPlugins
export default definePlugin({
    name: "FixSpotifyEmbeds",
    description: "Ses düzeyini özelleştirmenize izin vererek Spotify gömmelerinin inanılmaz yüksek sesli olmasını düzeltir",
    authors: [Devs.Ven],
    tags: ["Media", "Customisation"],
    settings,
});
