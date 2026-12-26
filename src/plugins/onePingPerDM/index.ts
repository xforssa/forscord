/*
 * Vencord, a Discord client mod
 * Copyright (c) 2023 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { definePluginSettings } from "@api/Settings";
import { Devs } from "@utils/constants";
import definePlugin, { OptionType } from "@utils/types";
import { MessageJSON } from "@vencord/discord-types";
import { ChannelType } from "@vencord/discord-types/enums";
import { ChannelStore, ReadStateStore, UserStore } from "@webpack/common";

const settings = definePluginSettings({
    channelToAffect: {
        type: OptionType.SELECT,
        displayName: "Etkilenecek DM Türü",
        description: "Eklentinin etkileyeceği DM türünü seçin",
        options: [
            { label: "İkisi de", value: "both_dms", default: true },
            { label: "Kullanıcı DM'leri", value: "user_dm" },
            { label: "Grup DM'leri", value: "group_dm" },
        ]
    },
    allowMentions: {
        type: OptionType.BOOLEAN,
        displayName: "Bahsetmelere İzin Ver",
        description: "@bahsetmeler için sesli bildirim al",
        default: false,
    },
    allowEveryone: {
        type: OptionType.BOOLEAN,
        displayName: "@everyone'a İzin Ver",
        description: "Grup DM'lerindeki @everyone ve @here için sesli bildirim al",
        default: false,
    },
});

export default definePlugin({
    name: "OnePingPerDM",
    description: "Okunmamış mesajlar DM'lerde bir kullanıcı tarafından birden çok kez gönderilirse yalnızca bir sesli bildirim alırsınız. Sınırı sıfırlamak için mesajları okuyun",
    tags: ["Notifications", "Customisation"],
    authors: [Devs.ProffDea],
    settings,
    patches: [
        {
            find: '"NotificationStore"',
            replacement: [
                {
                    match: /(\i\.\i\.getDesktopType\(\)===\i\.\i\.NEVER)\)/,
                    replace: "$&if(!$self.isPrivateChannelRead(arguments[0]?.message))return;else "
                },
                {
                    match: /sound:(\i\?\i:void 0,volume:)/,
                    replace: "sound:!$self.isPrivateChannelRead(arguments[0]?.message)?undefined:$1"
                }
            ]
        }
    ],
    isPrivateChannelRead(message: MessageJSON) {
        const channelType = ChannelStore.getChannel(message.channel_id)?.type;
        if (
            (channelType !== ChannelType.DM && channelType !== ChannelType.GROUP_DM) ||
            (channelType === ChannelType.DM && settings.store.channelToAffect === "group_dm") ||
            (channelType === ChannelType.GROUP_DM && settings.store.channelToAffect === "user_dm") ||
            (settings.store.allowMentions && message.mentions.some(m => m.id === UserStore.getCurrentUser().id)) ||
            (settings.store.allowEveryone && message.mention_everyone)
        ) {
            return true;
        }
        return ReadStateStore.getOldestUnreadMessageId(message.channel_id) === message.id;
    },
});
