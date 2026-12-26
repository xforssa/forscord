/*
 * Vencord, a Discord client mod
 * Copyright (c) 2024 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { definePluginSettings } from "@api/Settings";
import { Devs } from "@utils/constants";
import definePlugin, { OptionType } from "@utils/types";

const settings = definePluginSettings({
    defaultLayout: {
        type: OptionType.SELECT,
        displayName: "Varsayılan Düzen",
        options: [
            { label: "Liste", value: 1, default: true },
            { label: "Galeri", value: 2 }
        ],
        description: "Varsayılan olarak hangi düzenin kullanılacağı"
    },
    defaultSortOrder: {
        type: OptionType.SELECT,
        displayName: "Varsayılan Sıralama",
        options: [
            { label: "Son Etkin", value: 0, default: true },
            { label: "Paylaşım Tarihi", value: 1 }
        ],
        description: "Varsayılan olarak hangi sıralamanın kullanılacağı"
    }
});

export default definePlugin({
    name: "OverrideForumDefaults",
    description: "Varsayılan forum düzenini/sıralamasını geçersiz kılmanızı sağlar. Yine de kanal bazında değiştirebilirsiniz",
    tags: ["Servers", "Organisation", "Customisation"],
    authors: [Devs.Inbestigator],
    patches: [
        {
            find: "getDefaultLayout(){",
            replacement: [
                {
                    match: /}getDefaultLayout\(\){/,
                    replace: "$&return $self.getLayout();"
                },
                {
                    match: /}getDefaultSortOrder\(\){/,
                    replace: "$&return $self.getSortOrder();"
                }
            ]
        }
    ],

    getLayout: () => settings.store.defaultLayout,
    getSortOrder: () => settings.store.defaultSortOrder,

    settings
});
