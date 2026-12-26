/*
 * Vencord, a modification for Discord's desktop app
 * Copyright (c) 2023 Vendicated and contributors
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

import { definePluginSettings } from "@api/Settings";
import { OptionType } from "@utils/types";

export default definePluginSettings({
    notices: {
        type: OptionType.BOOLEAN,
        displayName: "Ekran Üstü Bildirimler",
        description: "Çıkarıldığınızda ekranınızın üst kısmında da bir bildirim göster (hiçbir bildirimi kaçırmak istemiyorsanız bunu kullanın).",
        default: false
    },
    offlineRemovals: {
        type: OptionType.BOOLEAN,
        displayName: "Çevrimdışıyken Çıkarılanlar",
        description: "Çevrimdışıyken çıkarıldıysanız Discord başlatılırken sizi bilgilendir.",
        default: true
    },
    friends: {
        type: OptionType.BOOLEAN,
        displayName: "Arkadaşlar",
        description: "Bir arkadaş sizi çıkardığında bildir",
        default: true
    },
    friendRequestCancels: {
        type: OptionType.BOOLEAN,
        displayName: "Arkadaşlık İsteği İptalleri",
        description: "Bir arkadaşlık isteği iptal edildiğinde bildir",
        default: true
    },
    servers: {
        type: OptionType.BOOLEAN,
        displayName: "Sunucular",
        description: "Bir sunucudan çıkarıldığınızda bildir",
        default: true
    },
    groups: {
        type: OptionType.BOOLEAN,
        displayName: "Gruplar",
        description: "Bir grup sohbetinden çıkarıldığınızda bildir",
        default: true
    }
});
