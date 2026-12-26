/*
 * Vencord, a Discord client mod
 * Copyright (c) 2026 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { useSettings } from "@api/Settings";
import ErrorBoundary from "@components/ErrorBoundary";
import { Heading } from "@components/Heading";
import { Margins } from "@components/margins";
import { Paragraph } from "@components/Paragraph";
import { IS_WINDOWS } from "@utils/constants";
import { Select } from "@webpack/common";

export function WindowsMaterialSettings() {
    const settings = useSettings(["windowsMaterial"]);

    if (!IS_WINDOWS || IS_WEB || !VencordNative.native.supportsWindowsMaterial()) return null;

    return (
        <ErrorBoundary noop>
            <Heading className={Margins.bottom8}>Arka Plan Malzemesi</Heading>
            <Paragraph className={Margins.bottom8}>
                Windows şeffaf arka plan efektleri. Şeffaflığı destekleyen bir tema gerekir, aksi halde bu ayar hiçbir şey yapmaz. Bu ayarı değiştirdikten sonra yeniden başlatma gerekir.
            </Paragraph>

            <Select
                placeholder="Yok"
                options={[
                    {
                        label: "Yok",
                        value: "none",
                        default: true
                    },
                    {
                        label: "Mica (arka planı boyamak için sistem temasını ve masaüstü duvar kâğıdını birleştirir)",
                        value: "mica"
                    },
                    {
                        label: "Sekmeli (daha güçlü arka plan renklendirmeli Mica varyantı)",
                        value: "tabbed"
                    },
                    {
                        label: "Akrilik (yarı saydam bir arka plan için Vesktop'un arkasındaki pencereyi bulanıklaştırır)",
                        value: "acrylic"
                    }
                ]}
                closeOnSelect={true}
                select={v => (settings.windowsMaterial = v)}
                isSelected={v => v === settings.windowsMaterial}
                serialize={s => s}
            />
        </ErrorBoundary>
    );
}
