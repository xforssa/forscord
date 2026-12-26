/*
 * Vencord, a Discord client mod
 * Copyright (c) 2024 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import gitHash from "~git-hash";
import gitRemote from "~git-remote";

export { gitHash, gitRemote };

// forscord, kendini Vencord olarak tanıtmaz; sunuculara kendi adıyla (ve biliniyorsa kendi deposuyla) bağlanır.
export const VENCORD_USER_AGENT = `forscord/${gitHash} (Vencord-based${gitRemote ? `; https://github.com/${gitRemote}` : ""})`;
