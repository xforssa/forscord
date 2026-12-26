/*
 * Vencord, a Discord client mod
 * Copyright (c) 2025 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { useSettings } from "@api/Settings";
import ErrorBoundary from "@components/ErrorBoundary";
import { Heading } from "@components/Heading";
import { Margins } from "@components/margins";
import { IS_MAC } from "@utils/constants";
import { identity } from "@utils/misc";
import { Select } from "@webpack/common";

export function MacOSVibrancySettings() {
    const settings = useSettings(["macosVibrancyStyle"]);

    if (!IS_MAC || IS_WEB) return null;

    return (
        <ErrorBoundary noop>
            <Heading className={Margins.bottom8}>macOS pencere saydamlık stili (yeniden başlatma gerekir)</Heading>
            <Select
                className={Margins.bottom20}
                placeholder="Pencere saydamlık stili"
                options={[
                    // Sorted from most opaque to most transparent
                    {
                        label: "Saydamlık yok", value: undefined
                    },
                    {
                        label: "Sayfa Altı (pencere renklendirme)",
                        value: "under-page"
                    },
                    {
                        label: "İçerik",
                        value: "content"
                    },
                    {
                        label: "Pencere",
                        value: "window"
                    },
                    {
                        label: "Seçim",
                        value: "selection"
                    },
                    {
                        label: "Başlık Çubuğu",
                        value: "titlebar"
                    },
                    {
                        label: "Üstbilgi",
                        value: "header"
                    },
                    {
                        label: "Kenar Çubuğu",
                        value: "sidebar"
                    },
                    {
                        label: "Araç İpucu",
                        value: "tooltip"
                    },
                    {
                        label: "Menü",
                        value: "menu"
                    },
                    {
                        label: "Açılır Pencere",
                        value: "popover"
                    },
                    {
                        label: "Tam Ekran Arayüz (şeffaf ama biraz mat)",
                        value: "fullscreen-ui"
                    },
                    {
                        label: "HUD (En şeffaf)",
                        value: "hud"
                    },
                ]}
                select={v => settings.macosVibrancyStyle = v}
                isSelected={v => settings.macosVibrancyStyle === v}
                serialize={identity}
            />
        </ErrorBoundary>
    );
}
