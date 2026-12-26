/*
 * Vencord, a modification for Discord's desktop app
 * Copyright (c) 2022 Sofia Lima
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

import { definePluginSettings, migratePluginSetting, migratePluginSettings } from "@api/Settings";
import { Button, LinkButton } from "@components/Button";
import { Card } from "@components/Card";
import { InlineCode } from "@components/CodeBlock";
import { Flex } from "@components/Flex";
import { Heading } from "@components/Heading";
import { Margins } from "@components/margins";
import { Paragraph } from "@components/Paragraph";
import { Devs } from "@utils/constants";
import { promptToRestart } from "@utils/promptToRestart";
import { useAwaiter, useForceUpdater } from "@utils/react";
import definePlugin, { OptionType } from "@utils/types";
import { Activity, ActivityAssets, ActivityButton } from "@vencord/discord-types";
import { ActivityFlags, ActivityStatusDisplayType, ActivityType } from "@vencord/discord-types/enums";
import { ApplicationAssetUtils, AuthenticationStore, FluxDispatcher, PresenceStore } from "@webpack/common";

import { LastFMScrobbler } from "./lastfm";
import { invalidateListenBrainzCache, ListenBrainzScrobbler } from "./listenbrainz";

export interface TrackData {
    name: string;
    album: string;
    artist: string;
    trackURL?: string;
    artistURL?: string;
    albumURL?: string;
    imageURL?: string;
    serviceName?: string;
}

export interface ScrobblerBackend {
    name: string,
    id: string,

    fetchTrackData(): Promise<TrackData | null>;
    getUserURL(username: string): string;
}

const enum NameFormat {
    StatusName = "status-name",
    ArtistFirst = "artist-first",
    SongFirst = "song-first",
    ArtistOnly = "artist",
    SongOnly = "song",
    AlbumName = "album",
    ServiceName = "service-name"
}

const DISCORD_APP_ID = "1108588077900898414";
const LASTFM_PLACEHOLDER_IMAGE_HASH = "2a96cbd8b46e442fc41c2b86b821562f";

async function getApplicationAsset(key: string): Promise<string> {
    return (await ApplicationAssetUtils.fetchAssetIds(DISCORD_APP_ID, [key]))[0];
}

function setActivity(activity: Activity | null) {
    FluxDispatcher.dispatch({
        type: "LOCAL_ACTIVITY_UPDATE",
        activity,
        socketId: "LastFM",
    });
}

export const settings = definePluginSettings({
    scrobblerBackend: {
        description: "Kullanılacak scrobbler arka ucu.",
        type: OptionType.SELECT,
        displayName: "Scrobbler Arka Ucu",
        options: [
            {
                "label": "Last.FM",
                "value": "lastfm",
                "default": true
            },
            {
                "label": "ListenBrainz",
                "value": "listenbrainz"
            },
            {
                "label": "ListenBrainz uyumlu (kendi sunucunuzda barındırılan)",
                "value": "listenbrainz-compatible"
            }
        ] as const
    },
    instanceBaseURL: {
        description: "ListenBrainz örneğinizin temel URL'si.",
        type: OptionType.STRING,
        displayName: "Örnek Temel URL'si",
        placeholder: "https://example.org",
        onChange: invalidateListenBrainzCache
    },
    instanceAPIBaseUrl: {
        description: "ListenBrainz API'nizin temel URL'si.",
        type: OptionType.STRING,
        displayName: "API Temel URL'si",
        placeholder: "https://api.example.org",
        onChange: invalidateListenBrainzCache
    },
    apiKey: {
        displayName: "API Anahtarı",
        description: "Last.fm API anahtarı. Last.fm Pro hesabı gereklidir",
        type: OptionType.STRING,
    },
    username: {
        description: "Kullanıcı adı",
        type: OptionType.STRING,
        displayName: "Kullanıcı Adı",
    },
    shareUsername: {
        description: "Scrobbler profiline bağlantı göster",
        type: OptionType.BOOLEAN,
        displayName: "Kullanıcı Adını Paylaş",
        default: false,
    },
    clickableLinks: {
        description: "Parça, sanatçı ve albüm adlarını tıklanabilir bağlantılara dönüştür",
        type: OptionType.BOOLEAN,
        displayName: "Tıklanabilir Bağlantılar",
        default: true,
    },
    hideWithSpotify: {
        description: "Spotify çalışıyorsa durumu gizle",
        type: OptionType.BOOLEAN,
        displayName: "Spotify ile Gizle",
        default: true,
    },
    hideWithActivity: {
        description: "Başka bir durumunuz varsa durumu gizle",
        type: OptionType.BOOLEAN,
        displayName: "Etkinlikle Gizle",
        default: false,
    },
    statusName: {
        description: "Özel durum metni. Şu değişkenleri kullanabilirsiniz: {artist} | {album} | {title}",
        type: OptionType.STRING,
        displayName: "Durum Adı",
        default: "some music",
    },
    statusDisplayType: {
        description: "Parça / sanatçı adını üye listesinde göster",
        type: OptionType.SELECT,
        displayName: "Durum Gösterim Türü",
        options: [
            {
                label: "Gösterme (genel dinleme mesajını gösterir)",
                value: "off"
            },
            {
                label: "Sanatçı adını göster",
                value: "artist",
                default: true
            },
            {
                label: "Parça adını göster",
                value: "track"
            }
        ]
    },
    nameFormat: {
        description: "Durum adında şarkı ve sanatçı adını göster",
        type: OptionType.SELECT,
        displayName: "Ad Biçimi",
        options: [
            {
                label: "Özel durum adını kullan",
                value: NameFormat.StatusName,
                default: true
            },
            {
                label: "Müzik servisi adını kullan (özel durum metnine geri döner)",
                value: NameFormat.ServiceName
            },
            {
                label: "'sanatçı - şarkı' biçimini kullan",
                value: NameFormat.ArtistFirst
            },
            {
                label: "'şarkı - sanatçı' biçimini kullan",
                value: NameFormat.SongFirst
            },
            {
                label: "Yalnızca sanatçı adını kullan",
                value: NameFormat.ArtistOnly
            },
            {
                label: "Yalnızca şarkı adını kullan",
                value: NameFormat.SongOnly
            },
            {
                label: "Albüm adını kullan (şarkının albümü yoksa özel durum metnine geri döner)",
                value: NameFormat.AlbumName
            }
        ],
    },
    useListeningStatus: {
        description: '"Oynuyor" yerine "Dinliyor" durumunu göster',
        type: OptionType.BOOLEAN,
        displayName: "Dinliyor Durumunu Kullan",
        default: false,
    },
    missingArt: {
        description: "Albüm veya albüm kapağı eksik olduğunda",
        type: OptionType.SELECT,
        displayName: "Eksik Kapak",
        options: [
            {
                label: "Büyük scrobbler logosunu kullan",
                value: "logo",
                default: true
            },
            {
                label: "Genel yer tutucuyu kullan",
                value: "placeholder"
            }
        ],
    },
    showLogo: {
        displayName: "Scrobbler Logosunu Göster",
        description: "Scrobbler servisinin logosunu albüm kapağının yanında göster",
        type: OptionType.BOOLEAN,
        default: true,
    },
    showAlbumCover: {
        description: "Albüm kapağını göster. Bunu devre dışı bırakmak bir yer tutucu gösterir. Müziğinizin uygunsuz kapakları varsa kullanışlıdır",
        type: OptionType.BOOLEAN,
        displayName: "Albüm Kapağını Göster",
        default: true,
    }
}, {
    apiKey: { hidden() { return this.store.scrobblerBackend !== "lastfm"; } },
    instanceBaseURL: { hidden() { return this.store.scrobblerBackend !== "listenbrainz-compatible"; } },
    instanceAPIBaseUrl: { hidden() { return this.store.scrobblerBackend !== "listenbrainz-compatible"; } },
});

const hasInvalidCustomInstance = () => settings.store.scrobblerBackend === "listenbrainz-compatible" && (!settings.store.instanceAPIBaseUrl || !settings.store.instanceBaseURL);

function CustomInstanceAboutComponent() {
    const { instanceAPIBaseUrl, instanceBaseURL } = settings.store;

    const [signal, forceUpdate] = useForceUpdater(true);

    const [cspAllowed] = useAwaiter(async () => {
        if (!instanceAPIBaseUrl || !instanceBaseURL) return true;
        return await VencordNative.csp.isDomainAllowed(instanceAPIBaseUrl, ["connect-src"]) && await VencordNative.csp.isDomainAllowed(instanceBaseURL, ["connect-src"]);
    }, { fallbackValue: true, deps: [instanceAPIBaseUrl, instanceBaseURL, signal] });

    if (!instanceAPIBaseUrl || !instanceBaseURL)
        return (
            <Card variant="danger">
                <Heading className={Margins.bottom8}>Geçersiz ListenBrainz uyumlu örnek</Heading>
                <Paragraph>Özel ListenBrainz örneğiniz için hem <b>API Temel URL'sini</b> hem de <b>Örnek Temel URL'sini</b> girin veya ListenBrainz/Last.FM'e geri dönün</Paragraph>
            </Card>
        );

    if (!cspAllowed)
        return (
            <Card variant="warning">
                <Heading className={Margins.bottom8}>forscord'un ListenBrainz örneğine bağlanmasına izin ver</Heading>
                <Paragraph>Özel ListenBrainz örneğinizi kullanmak için önce forscord'un ona bağlanmasına izin vermelisiniz.</Paragraph>
                <Button
                    size="small"
                    className={Margins.top8}
                    variant="secondary"
                    onClick={async () => {
                        for (const host of [instanceAPIBaseUrl, instanceBaseURL]) {
                            const res = await VencordNative.csp.requestAddOverride(host, ["connect-src"], "MusicRichPresence");
                            if (!res) return;
                        }
                        forceUpdate();
                        promptToRestart("relaunch");
                    }}
                >
                    Örneğe İzin Ver
                </Button>
            </Card>
        );

    return null;
}

migratePluginSettings("MusicRichPresence", "LastFMRichPresence");
migratePluginSetting("MusicRichPresence", "showLastFmLogo", "showLogo");
export default definePlugin({
    name: "MusicRichPresence",
    description: "Last.FM/ListenBrainz için Zengin Durum",
    tags: ["Activity", "Media"],
    searchTerms: ["lastfm", "LastFMRichPresence"],
    authors: [Devs.Rini, Devs.Ven, Devs.angelcube, Devs.RuiNtD, Devs.blahajZip, Devs.archeruwu],

    settings,

    settingsAboutComponent() {
        if (settings.store.scrobblerBackend === "lastfm")
            return (
                <Card>
                    <Flex flexDirection="column" gap="0.5em">
                        <Heading tag="h4">Last.fm API anahtarları hakkında</Heading>
                        <Paragraph>API anahtarı almak için Last.fm Pro aboneliğine ($5/ay) ihtiyacınız var. Pro'nuz varsa bir API anahtarı oluşturup ayarlara girin.</Paragraph>
                        <Paragraph>Pro aboneliği olmayanlar için forscord, verileri Last.fm'den çekmeye çalışır. Bu, kendi API anahtarınızı kullanmaktan daha az güvenilir olabilir.</Paragraph>
                    </Flex>

                    <Flex flexDirection="column" gap="0.5em" className={Margins.top20}>
                        <Heading>Ücretsiz API anahtarı nasıl alınır</Heading>
                        <Paragraph>
                            Web Scrobbler, OpenScrobbler, fmbot gibi diğer Last.fm uygulamalarının API anahtarını kullanabilirsiniz.
                            <br />
                            Bunlardan birinde oturum açmaya başlayın, ardından açılan URL'ye bakın ve şu ifadeden sonraki değeri kopyalayın: <InlineCode>api_key=</InlineCode>
                        </Paragraph>
                        <Paragraph>API anahtarı şuna benzer: <InlineCode>03552f830bf9482684402edae8553301</InlineCode> (bu gerçek değil)</Paragraph>
                        <Paragraph>Bu uygulamalara Last.fm tarafından özel muamele yapılır, bu yüzden endişelenmenize gerek yok.</Paragraph>
                    </Flex>

                    <Flex flexDirection="column" gap="0.5em" className={Margins.top20}>
                        <Heading>API anahtarı nasıl oluşturulur</Heading>
                        <Paragraph><strong>Application name</strong> (Uygulama adı) ve <strong>Application description</strong> (Uygulama açıklaması) alanlarına herhangi bir şey yazın, gerisini boş bırakın.</Paragraph>
                        <LinkButton size="small" href="https://www.last.fm/api/account/create">API Anahtarı Oluştur</LinkButton>
                    </Flex>
                </Card>
            );

        if (settings.store.scrobblerBackend === "listenbrainz-compatible")
            return <CustomInstanceAboutComponent />;

        return null;
    },

    start() {
        this.updatePresence();
        this.updateInterval = setInterval(() => { this.updatePresence(); }, 16000);
    },

    stop() {
        clearInterval(this.updateInterval);
    },

    async updatePresence() {
        const { username } = settings.store;

        if (!username) return;
        if (hasInvalidCustomInstance()) return;

        setActivity(await this.getActivity());
    },

    getLargeImage(track: TrackData): string | undefined {
        if (settings.store.showAlbumCover && track.imageURL && !track.imageURL.includes(LASTFM_PLACEHOLDER_IMAGE_HASH))
            return track.imageURL;

        if (settings.store.missingArt === "placeholder")
            return "placeholder";
    },

    async getActivity(): Promise<Activity | null> {
        if (settings.store.hideWithActivity) {
            if (PresenceStore.getActivities(AuthenticationStore.getId()).some(a => a.application_id !== DISCORD_APP_ID && a.type !== ActivityType.CUSTOM_STATUS)) {
                return null;
            }
        }

        if (settings.store.hideWithSpotify) {
            if (PresenceStore.getActivities(AuthenticationStore.getId()).some(a => a.type === ActivityType.LISTENING && a.application_id !== DISCORD_APP_ID)) {
                // there is already music status because of Spotify or richerCider (probably more)
                return null;
            }
        }

        const scrobbler = settings.store.scrobblerBackend === "lastfm" ? LastFMScrobbler : ListenBrainzScrobbler;

        const trackData = await scrobbler.fetchTrackData();
        if (!trackData) return null;

        const largeImage = this.getLargeImage(trackData);
        const assets: ActivityAssets = largeImage ?
            {
                large_image: await getApplicationAsset(largeImage),
                large_text: trackData.album || undefined,
                ...(settings.store.showLogo && {
                    small_image: await getApplicationAsset(`${scrobbler.id}-small`),
                    small_text: scrobbler.id
                }),
            } : {
                large_image: await getApplicationAsset(`${scrobbler.id}-large`),
                large_text: trackData.album || undefined,
            };

        const buttons: ActivityButton[] = [];

        if (settings.store.shareUsername) {
            buttons.push({
                label: `${scrobbler.name} Profili`,
                url: scrobbler.getUserURL(settings.store.username!)
            });
        }

        const statusName = (() => {
            switch (settings.store.nameFormat) {
                case NameFormat.ArtistFirst:
                    return trackData.artist + " - " + trackData.name;
                case NameFormat.SongFirst:
                    return trackData.name + " - " + trackData.artist;
                case NameFormat.ArtistOnly:
                    return trackData.artist;
                case NameFormat.SongOnly:
                    return trackData.name;
                case NameFormat.AlbumName:
                    return trackData.album || settings.store.statusName
                        .replaceAll("{artist}", trackData.artist || "")
                        .replaceAll("{album}", trackData.album || "")
                        .replaceAll("{title}", trackData.name || "");
                case NameFormat.ServiceName:
                    return trackData.serviceName || settings.store.statusName
                        .replaceAll("{artist}", trackData.artist || "")
                        .replaceAll("{album}", trackData.album || "")
                        .replaceAll("{title}", trackData.name || "");
                default:
                    return settings.store.statusName
                        .replaceAll("{artist}", trackData.artist || "")
                        .replaceAll("{album}", trackData.album || "")
                        .replaceAll("{title}", trackData.name || "");
            }
        })();

        const activity: Activity = {
            application_id: DISCORD_APP_ID,
            name: statusName,

            details: trackData.name,
            state: trackData.artist,
            status_display_type: {
                "off": ActivityStatusDisplayType.NAME,
                "artist": ActivityStatusDisplayType.STATE,
                "track": ActivityStatusDisplayType.DETAILS
            }[settings.store.statusDisplayType],

            assets,

            buttons: buttons.length ? buttons.map(v => v.label) : undefined,
            metadata: {
                button_urls: buttons.map(v => v.url),
            },

            type: settings.store.useListeningStatus ? ActivityType.LISTENING : ActivityType.PLAYING,
            flags: ActivityFlags.INSTANCE,
        };

        if (settings.store.clickableLinks) {
            activity.details_url = trackData.trackURL;
            activity.state_url = trackData.artistURL;

            if (trackData.album) {
                activity.assets!.large_url = trackData.albumURL;
            }
        }

        return activity;
    }
});
