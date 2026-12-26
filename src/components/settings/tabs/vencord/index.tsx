/*
 * Vencord, a modification for Discord's desktop app
 * Copyright (c) 2022 Vendicated and contributors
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

import { openNotificationLogModal } from "@api/Notifications/notificationLog";
import { useSettings } from "@api/Settings";
import { Divider } from "@components/Divider";
import { FormSwitch } from "@components/FormSwitch";
import { Heading } from "@components/Heading";
import { FolderIcon, GithubIcon, LogIcon, PaintbrushIcon, RestartIcon } from "@components/Icons";
import { Link } from "@components/Link";
import { Margins } from "@components/margins";
import { Paragraph } from "@components/Paragraph";
import { QuickAction, QuickActionCard } from "@components/settings/QuickAction";
import { SpecialCard } from "@components/settings/SpecialCard";
import { SettingsTab, wrapTab } from "@components/settings/tabs/BaseTab";
import { openContributorModal } from "@components/settings/tabs/plugins/ContributorModal";
import { openPluginModal } from "@components/settings/tabs/plugins/PluginModal";
import NoTrack from "@plugins/_core/noTrack";
import SettingsPlugin from "@plugins/_core/settings";
import { gitRemote } from "@shared/vencordUserAgent";
import { IS_WINDOWS } from "@utils/constants";
import { isPluginDev } from "@utils/misc";
import { relaunch } from "@utils/native";
import { promptToRestart } from "@utils/promptToRestart";
import { React, useMemo, UserStore } from "@webpack/common";

import { DonateButtonComponent, isDonor } from "./DonateButton";
import { MacOSVibrancySettings } from "./MacVibrancySettings";
import { NotificationSection } from "./NotificationSettings";
import { openPlayground } from "./playground";
import { WindowsMaterialSettings } from "./WindowsMaterialSettings";

const DEFAULT_DONATE_IMAGE = "https://cdn.discordapp.com/emojis/1026533090627174460.png";
const SHIGGY_DONATE_IMAGE = "https://media.discordapp.net/stickers/1039992459209490513.png";
const VENNIE_DONATOR_IMAGE = "https://cdn.discordapp.com/emojis/1238120638020063377.png";
const COZY_CONTRIB_IMAGE = "https://cdn.discordapp.com/emojis/1026533070955872337.png";
const DONOR_BACKGROUND_IMAGE = "https://media.discordapp.net/stickers/1311070116305436712.png?size=2048";
const CONTRIB_BACKGROUND_IMAGE = "https://media.discordapp.net/stickers/1311070166481895484.png?size=2048";

type KeysOfType<Object, Type> = {
    [K in keyof Object]: Object[K] extends Type ? K : never;
}[keyof Object];

function AboutSection() {
    return (
        <section className={Margins.top16}>
            <Heading className={Margins.bottom8}>Hakkında</Heading>
            <Paragraph className={Margins.bottom8}>
                forscord, <Link href="https://github.com/Vendicated/Vencord">Vencord</Link> projesine
                (Vendicated ve katkıda bulunanlar) dayanan, Türkçe arayüzlü ve bağımsız bir projedir.
                Vencord ekibinin resmî bir ürünü değildir; Discord Inc. ile de bağlantısı yoktur.
            </Paragraph>
            <Paragraph className={Margins.bottom8}>
                Telif hakkı © Vendicated ve katkıda bulunanlar (Vencord) ve forscord katkıda bulunanları.
                forscord, <Link href="https://www.gnu.org/licenses/gpl-3.0.html">GNU Genel Kamu Lisansı v3.0</Link> (veya
                sonraki sürümler) kapsamında dağıtılan özgür bir yazılımdır. Bu program HİÇBİR GARANTİ vermez.
                {gitRemote
                    ? <> Kaynak kodu: <Link href={"https://github.com/" + gitRemote}>{"github.com/" + gitRemote}</Link>.</>
                    : null}
            </Paragraph>
        </section>
    );
}

function Switches() {
    const settings = useSettings([
        "useQuickCss",
        "blockPhoenix",
        "disableBackgroundOptimization",
        "enableReactDevtools",
        "frameless",
        "nativeTitleBar",
        "transparent",
        "winCtrlQ",
        "disableMinSize"
    ]);
    const { disableAnalytics } = NoTrack.settings.use(["disableAnalytics"]);

    const Switches = [
        {
            key: "useQuickCss",
            title: "Özel CSS'i Etkinleştir",
            description: "Yapılandırdığınız QuickCSS'i uygula"
        },
        {
            value: disableAnalytics,
            updateSetting(newValue) {
                NoTrack.settings.store.disableAnalytics = newValue;
            },
            reactKey: "NoTrack::disableAnalytics",
            key: null!,
            title: "Discord Analitiğini Engelle",
            description: NoTrack.settings.def.disableAnalytics.description,
            restartRequired: NoTrack.settings.def.disableAnalytics.restartNeeded,
        },
        IS_DISCORD_DESKTOP && {
            key: "blockPhoenix",
            title: "Discord Phoenix'i Engelle",
            description: "Discord'un, forscord tarafından desteklenmeyen Phoenix'e geçmesini engelle",
            restartRequired: true
        },
        IS_DISCORD_DESKTOP && {
            key: "disableBackgroundOptimization",
            title: "Arka Plan Optimizasyonunu Devre Dışı Bırak",
            description: "Uygulama penceresi tam odakta olmasa bile güncellenmeye devam eder. Discord'un yüklemeyi bırakması / bağlantının kopması sorununu çözer",
            restartRequired: true
        },
        IS_DISCORD_DESKTOP && {
            key: "nativeTitleBar",
            title: "Discord'un özel başlık çubuğuna ek olarak sistemin başlık çubuğunu etkinleştir",
            restartRequired: true
        },
        !IS_WEB && {
            key: "transparent",
            title: "Pencere şeffaflığını etkinleştir",
            description: "Şeffaflığı destekleyen bir tema gerekir, aksi halde bu ayar hiçbir şey yapmaz. Yan etki olarak pencerenin yeniden boyutlandırılmasını engeller",
            restartRequired: true
        },
        IS_DISCORD_DESKTOP && {
            key: "disableMinSize",
            title: "Minimum pencere boyutunu devre dışı bırak",
            description: "Pencereyi Discord'un asgari boyutundan bile küçük olmak üzere istediğiniz boyuta getirmenizi sağlar",
            restartRequired: true
        },
        !IS_WEB && IS_WINDOWS && {
            key: "winCtrlQ",
            title: "Discord'u kapatmak için Ctrl+Q kısayolunu kaydet (Alt+F4'e alternatif)",
            restartRequired: true
        },
        !IS_WEB && {
            key: "enableReactDevtools",
            title: "React Geliştirici Araçlarını Etkinleştir",
            description: "Esas olarak eklenti geliştiricileri için yararlıdır. Ne olduğunu bilmiyorsanız bunu yok sayın",
            restartRequired: true
        },
    ] satisfies Array<false | {
        key: KeysOfType<typeof settings, boolean>;
        reactKey?: string;
        title: string;
        description?: string;
        restartRequired?: boolean;
        updateSetting?(newValue: boolean): void;
        value?: boolean;
    }>;

    return Switches.map(setting => {
        if (!setting) {
            return null;
        }

        const { reactKey, key, value, title, description, restartRequired, updateSetting = v => (settings[key] = v) } = setting;

        return (
            <FormSwitch
                key={reactKey ?? key}
                title={title}
                description={description}
                value={value ?? settings[key]}
                hideBorder
                onChange={v => {
                    updateSetting(v);

                    if (restartRequired) {
                        promptToRestart("relaunch");
                    }
                }}
            />
        );
    });
}

function VencordSettings() {
    const donateImage = useMemo(() =>
        Math.random() > 0.5 ? DEFAULT_DONATE_IMAGE : SHIGGY_DONATE_IMAGE,
        []
    );

    const user = UserStore?.getCurrentUser();

    return (
        <SettingsTab>
            {isDonor(user?.id)
                ? (
                    <SpecialCard
                        title="Bağışlar"
                        subtitle="Bağış yaptığınız için teşekkürler!"
                        description="Avantajlarınızı istediğiniz zaman @vending.machine kullanıcısına mesaj atarak yönetebilirsiniz."
                        cardImage={VENNIE_DONATOR_IMAGE}
                        backgroundImage={DONOR_BACKGROUND_IMAGE}
                        backgroundColor="#ED87A9"
                    >
                        <DonateButtonComponent />
                    </SpecialCard>
                )
                : (
                    <SpecialCard
                        title="Orijinal Projeyi Destekleyin"
                        description="forscord, Vencord projesine dayanır. Lütfen bağış yaparak orijinal Vencord projesinin geliştirilmesine destek olmayı düşünün!"
                        cardImage={donateImage}
                        backgroundImage={DONOR_BACKGROUND_IMAGE}
                        backgroundColor="#c3a3ce"
                    >
                        <DonateButtonComponent />
                    </SpecialCard>
                )
            }

            {isPluginDev(user?.id) && (
                <SpecialCard
                    title="Katkılar"
                    subtitle="Katkıda bulunduğunuz için teşekkürler!"
                    description="Orijinal Vencord projesine katkıda bulunduğunuz için artık havalı yeni bir rozetiniz var!"
                    cardImage={COZY_CONTRIB_IMAGE}
                    backgroundImage={CONTRIB_BACKGROUND_IMAGE}
                    backgroundColor="#EDCC87"
                    buttonTitle="Katkılarınızı görün"
                    buttonOnClick={() => openContributorModal(user)}
                />
            )}

            <section>
                <Heading className={Margins.bottom8}>Hızlı İşlemler</Heading>

                <QuickActionCard>
                    <QuickAction
                        Icon={LogIcon}
                        text="Bildirim Günlüğü"
                        action={openNotificationLogModal}
                    />
                    <QuickAction
                        Icon={PaintbrushIcon}
                        text="QuickCSS'i Düzenle"
                        action={() => VencordNative.quickCss.openEditor()}
                    />
                    {!IS_WEB && (
                        <>
                            <QuickAction
                                Icon={RestartIcon}
                                text="Discord'u Yeniden Başlat"
                                action={relaunch}
                            />
                            <QuickAction
                                Icon={FolderIcon}
                                text="Ayarlar Klasörünü Aç"
                                action={() => VencordNative.settings.openFolder()}
                            />
                        </>
                    )}
                    {gitRemote && (
                        <QuickAction
                            Icon={GithubIcon}
                            text="Kaynak Kodunu Görüntüle"
                            action={() => VencordNative.native.openExternal("https://github.com/" + gitRemote)}
                        />
                    )}
                    {IS_DEV && <QuickAction
                        Icon={PaintbrushIcon}
                        text="Bileşen Deneme Alanını Aç"
                        action={() => openPlayground()}
                    />}
                </QuickActionCard>
            </section>

            <Divider />

            <section className={Margins.top16}>
                <Heading className={Margins.bottom8}>Ayarlar</Heading>
                <Paragraph className={Margins.bottom20} style={{ color: "var(--text-muted)" }}>
                    İpucu: Bu ayarlar bölümünün konumunu{" "}
                    <a onClick={() => openPluginModal(SettingsPlugin)}>
                        Ayarlar eklentisinin ayarlarından
                    </a> değiştirebilirsiniz.
                </Paragraph>

                <div className="vc-settings-switches">
                    <Switches />
                </div>
            </section>


            <MacOSVibrancySettings />
            <WindowsMaterialSettings />

            <NotificationSection />

            <Divider />

            <AboutSection />
        </SettingsTab>
    );
}

export default wrapTab(VencordSettings, "forscord Ayarları");
