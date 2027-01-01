using System.Security.Cryptography;
using System.Text;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Utils.Json;
using Path = System.IO.Path;

namespace traderJeronimo;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 1)]
public class JeronimoQuestService(
    CustomQuestService customQuestService,
    TemplateTable templateTable,
    TradersTable tradersTable,
    LocaleTable localeTable,
    ImageRouter imageRouter,
    ISptLogger<JeronimoQuestService> logger)
{
    private const string QuestIconRoute = "/files/quest/icon/jeronimo_quest_banner";

    private static readonly MongoId RoublesId = new("5449016a4bdc2d6f028b456f");

    // Quest handover item templates (SPT 5.0.1 verified)
    private static readonly MongoId BoltsId = new("57347c5b245977448d35f6e1");
    private static readonly MongoId ScrewNutsId = new("57347c77245977448d35f6e2");
    private static readonly MongoId WrenchId = new("590c311186f77424d1667482");
    private static readonly MongoId WiresId = new("5c06779c86f77426e00dd782");
    private static readonly MongoId PowerCordId = new("59e36c6f86f774176c10a2a7");
    private static readonly MongoId SparkPlugId = new("590a3c0a86f774385a33c450");
    private static readonly MongoId GunpowderKiteId = new("590c5a7286f7747884343aea");
    private static readonly MongoId MetalScissorsId = new("5d40419286f774318526545f");
    private static readonly MongoId CorrugatedHoseId = new("59e35cbb86f7741778269d83");
    private static readonly MongoId MetalSparePartsId = new("61bf7b6302b3924be92fa8c3");
    private static readonly MongoId ElectricDrillId = new("59e35de086f7741778269d84");
    private static readonly MongoId GunpowderEagleId = new("5d6fc78386f77449d825f9dc");
    private static readonly MongoId ElectricMotorId = new("5d1b2fa286f77425227d1674");
    private static readonly MongoId PcbId = new("590a3b0486f7743954552bdb");
    private static readonly MongoId PressureGaugeId = new("5d1b327086f7742525194449");
    private static readonly MongoId MilitaryCableId = new("5d0375ff86f774186372f685");
    private static readonly MongoId MilitaryPowerFilterId = new("5d0378d486f77420421a5ff4");
    private static readonly MongoId GunpowderHawkId = new("5d6fc87386f77449db3db94e");
    private static readonly MongoId VirtexId = new("5c05308086f7746b2101e90b");
    private static readonly MongoId MilitaryTubeId = new("619cbf476b8a1b37a54eebf8");

    // Reward & QuestAssort unlock templates
    private static readonly MongoId Box9x19Ap63Id = new("65702591c5d7d4cb4d07857c");
    private static readonly MongoId Box762x39BpId = new("64acea16c4eda9354b0226b0");
    private static readonly MongoId Box762x51M61Id = new("6570254fcfc010a0f5006a22");
    private static readonly MongoId Box50BmgSlapId = new("68e915dfd996b7754e0f25c9");
    private static readonly MongoId Box338ApId = new("6489848173c462723909a14b");
    private static readonly MongoId Box762x51M993Id = new("648984e3f09d032aa9399d53");
    private static readonly MongoId Box545IgolnikId = new("657025ebc5d7d4cb4d078588");
    private static readonly MongoId Box556SsaApId = new("65702681bfc87b3a3409325f");
    private static readonly MongoId LedxId = new("5c0530ee86f774697952d952");

    private static readonly MongoId[] Quest9UnlockTemplates =
    [
        Box50BmgSlapId,
        Box338ApId,
        Box762x51M993Id,
        Box545IgolnikId,
        Box556SsaApId,
        LedxId
    ];

    private static readonly List<string> ScavRoles =
    [
        "assault",
        "assaultGroup",
        "savage",
        "marksman"
    ];

    private static readonly List<string> BossRoles =
    [
        "bossBoar",
        "bossBully",
        "bossBullyBlackDiv",
        "bossGluhar",
        "bossKilla",
        "bossKillaAgro",
        "bossKnight",
        "bossKojaniy",
        "bossKolontay",
        "bossPartisan",
        "bossSanitar",
        "bossTagilla",
        "bossTagillaAgro",
        "bossWedge",
        "bossWedgeLab",
        "bossZryachiy"
    ];

    public void RegisterQuests(MongoId traderId, string dataFolderPath)
    {
        imageRouter.AddRoute(QuestIconRoute, Path.Combine(dataFolderPath, "jeronimo_quest.jpg"));
        var actImages = Enumerable.Range(1, 3).ToDictionary(act => act, act => RegisterActImage(act, dataFolderPath));
        var unlockOffers = FindUnlockOffers(traderId, Quest9UnlockTemplates);

        var dogtagTemplates = CollectDogtagTemplates();

        var q1Id = Id("q1");
        var q2Id = Id("q2");
        var q3Id = Id("q3");
        var q4Id = Id("q4");
        var q5Id = Id("q5");
        var q6Id = Id("q6");
        var q7Id = Id("q7");
        var q8Id = Id("q8");
        var q9Id = Id("q9");

        var definitions = new List<QuestDefinition>
        {
            // ===================== ACT I: Hands On (The Builder) -> LL2 (+0.21 rep) =====================
            new(
                QuestId: q1Id,
                PreviousQuestId: null,
                MinLevel: 1,
                Act: 1,
                QuestType: QuestTypeEnum.PickUp,
                XpReward: 2500,
                StandingReward: 0.07,
                RoublesReward: 25000,
                StartAmmoBoxes: [],
                RewardAmmoBoxes: [],
                UnlockTemplates: [],
                En: new QuestLocale(
                    "Makeshift Worksite",
                    "Name's Jeronimo. I'm a long way from Motuca, back in Brazil. I came to Tushonka to put up industrial sheds, and I was still on site when they closed the roads. I lost half my tools getting out of the yard. You'll see hardware on my shelf, but every piece is already promised to someone, and I don't go back on my word. So I need fresh parts from the field: bolts, screw nuts, a wrench. And get out of Customs alive once, so I know you can make the trip. Help me raise this bench and I'll help you raise your hideout.",
                    "Solid work. The bench is bolted down and doesn't even wobble. Come back soon: next I need power.",
                    "Lost the parts on the way? It happens. Catch your breath and try again.",
                    "Check the sheds and toolboxes, and only bring me parts you pulled out yourself. And come back from Customs alive, all right?"
                ),
                Po: new QuestLocale(
                    "Canteiro Improvisado",
                    "Prazer, Jeronimo. Sou de Motuca, interior de São Paulo. Vim a Tushonka erguer galpão industrial e ainda estava na obra quando fecharam as estradas. Perdi metade das ferramentas saindo do canteiro. Você vai ver material na minha prateleira, mas cada peça já está prometida, e eu não volto atrás na palavra. Então preciso de peça nova, tirada de campo: parafusos, porcas e uma chave de boca. E saia com vida de Customs uma vez, pra eu saber que você aguenta o caminho. Me ajuda a levantar esta bancada que eu te ajudo a levantar o seu esconderijo.",
                    "Serviço bem feito. A bancada está firme, nem balança. Volta logo: agora preciso de energia.",
                    "Perdeu as peças no caminho? Acontece. Respira e tenta de novo.",
                    "Olha nos galpões e nas caixas de ferramentas, e só me traz peça que você mesmo tirou de lá. E volta de Customs com vida, combinado?"
                ),
                Objectives:
                [
                    Handover(q1Id, 0, [BoltsId], 2, true, 0,
                        "Hand over 2 found-in-raid Bolts",
                        "Entregue 2 Parafusos encontrados em raid"),
                    Handover(q1Id, 1, [ScrewNutsId], 2, true, 0,
                        "Hand over 2 found-in-raid Screw nuts",
                        "Entregue 2 Porcas de parafuso encontradas em raid"),
                    Handover(q1Id, 2, [WrenchId], 1, true, 0,
                        "Hand over 1 found-in-raid Wrench",
                        "Entregue 1 Chave de boca encontrada em raid"),
                    SurviveMap(q1Id, 3, ["bigmap"], 1,
                        "Survive and extract from Customs once",
                        "Sobreviva e extraia de Customs 1 vez")
                ]
            ),

            new(
                QuestId: q2Id,
                PreviousQuestId: q1Id,
                MinLevel: 7,
                Act: 1,
                QuestType: QuestTypeEnum.Completion,
                XpReward: 5000,
                StandingReward: 0.07,
                RoublesReward: 40000,
                StartAmmoBoxes: [],
                RewardAmmoBoxes: [],
                UnlockTemplates: [],
                En: new QuestLocale(
                    "Power to the Workshop",
                    "A bench without power is just a table. I have a generator and a lathe, both dead since the evacuation. I need wires, power cords and a spark plug, all from the field: what I had in stock went out to people who paid before you got here. One more thing. Scavs are stripping cable from the industrial sheds around Customs and Interchange. Thin them out, or there won't be a meter of copper left for anyone.",
                    "Hear that? That's the generator. First time in months I can see what I'm doing after sundown. Now this is a workshop.",
                    "Still working by candlelight here. Give it another go.",
                    "Wires, cords, spark plug. And keep those Scavs off the cables on Customs and Interchange."
                ),
                Po: new QuestLocale(
                    "Energia na Oficina",
                    "Bancada sem energia é só mesa. Tenho um gerador e um torno, os dois parados desde a evacuação. Preciso de fios, cabos de alimentação e uma vela de ignição, tudo de campo: o que eu tinha em estoque foi pra quem pagou antes de você chegar. Mais uma coisa: os Scavs estão arrancando cabo dos galpões em Customs e Interchange. Dá uma limpada por lá, senão não sobra um metro de cobre pra ninguém.",
                    "Está ouvindo? É o gerador. Faz meses que eu não enxergava o que estou fazendo depois que escurece. Agora sim isto aqui é uma oficina.",
                    "Continuo trabalhando à luz de vela. Tenta mais uma vez.",
                    "Fios, cabos e vela de ignição. E tira aqueles Scavs de perto da fiação em Customs e Interchange."
                ),
                Objectives:
                [
                    Handover(q2Id, 0, [WiresId], 2, true, 0,
                        "Hand over 2 found-in-raid Bundles of wires",
                        "Entregue 2 Fios encontrados em raid"),
                    Handover(q2Id, 1, [PowerCordId], 2, true, 0,
                        "Hand over 2 found-in-raid Power cords",
                        "Entregue 2 Cabos de alimentação encontrados em raid"),
                    Handover(q2Id, 2, [SparkPlugId], 1, true, 0,
                        "Hand over 1 found-in-raid Spark plug",
                        "Entregue 1 Vela de ignição encontrada em raid"),
                    KillScavs(q2Id, 3, ["bigmap", "Interchange"], 5,
                        "Eliminate 5 Scavs on Customs or Interchange",
                        "Elimine 5 Scavs em Customs ou Interchange")
                ]
            ),

            new(
                QuestId: q3Id,
                PreviousQuestId: q2Id,
                MinLevel: 12,
                Act: 1,
                QuestType: QuestTypeEnum.Completion,
                XpReward: 8500,
                StandingReward: 0.07,
                RoublesReward: 60000,
                StartAmmoBoxes: [],
                RewardAmmoBoxes: [Box9x19Ap63Id],
                UnlockTemplates: [],
                En: new QuestLocale(
                    "Gunpowder in the Concrete",
                    "I'll be straight with you. People still need walls, but what they ask me for every day is ammunition that doesn't fail. I have a hydraulic press that used to test concrete samples. With the right dies, it seats a bullet straighter than most factories. Bring me Kite powder and metal cutting scissors for the first batch. And clear out some Scavs while you're at it: I don't want anyone sniffing around when this place starts to smell of powder.",
                    "First batch done: every round the same weight, every primer seated flush. Take a box of AP 6.3, you earned it. You have my trust now. Keep gaining experience and keep buying from me, and the next shelf opens.",
                    "The press is ready and the powder isn't. Come back when you have it.",
                    "Kite powder, scissors, and fewer Scavs near my door. Keep the powder dry."
                ),
                Po: new QuestLocale(
                    "Pólvora no Cimento",
                    "Vou ser direto. O pessoal ainda precisa de parede, mas o que me pedem todo dia é munição que não falha. Tenho uma prensa hidráulica que servia pra testar corpo de prova de concreto. Com a matriz certa, ela assenta projétil mais reto que muita fábrica. Me traz pólvora Kite e uma tesoura de corte de metais pro primeiro lote. E aproveita pra limpar uns Scavs: não quero ninguém rondando quando isto aqui começar a cheirar a pólvora.",
                    "Primeiro lote pronto: tudo com o mesmo peso, toda espoleta bem assentada. Leva uma caixa de AP 6.3, você mereceu. Minha confiança você já tem. Ganha mais experiência, continua comprando comigo, e a próxima prateleira se abre.",
                    "A prensa está pronta, a pólvora não. Volta quando conseguir.",
                    "Pólvora Kite, tesoura e menos Scav perto da minha porta. E não deixa a pólvora molhar."
                ),
                Objectives:
                [
                    Handover(q3Id, 0, [GunpowderKiteId], 2, true, 0,
                        "Hand over 2 found-in-raid Gunpowder \"Kite\"",
                        "Entregue 2 Pólvoras \"Kite\" encontradas em raid"),
                    Handover(q3Id, 1, [MetalScissorsId], 1, true, 0,
                        "Hand over 1 found-in-raid Metal cutting scissors",
                        "Entregue 1 Tesoura de corte de metais encontrada em raid"),
                    KillScavs(q3Id, 2, null, 8,
                        "Eliminate 8 Scavs on any location",
                        "Elimine 8 Scavs em qualquer mapa")
                ]
            ),

            // ===================== ACT II: From Masonry to Ballistics -> LL3 (+0.25 rep, total 0.46) =====================
            new(
                QuestId: q4Id,
                PreviousQuestId: q3Id,
                MinLevel: 16,
                Act: 2,
                QuestType: QuestTypeEnum.PickUp,
                XpReward: 12000,
                StandingReward: 0.08,
                RoublesReward: 85000,
                StartAmmoBoxes: [],
                RewardAmmoBoxes: [],
                UnlockTemplates: [],
                En: new QuestLocale(
                    "Structural Reinforcement",
                    "Word about my ammunition got around, and yesterday I had visitors. Three men, polite, clean boots. They said their boss takes a cut of everything made in this region. I told them I only pay for cement. They looked at my press for a long time before they left. They'll be back, so I'm bracing the walls and redoing the ventilation. I need hoses, metal parts and a drill that hasn't seen ten years of work like mine. And find me a way out: leave through Woods or Shoreline twice and tell me what the road looks like.",
                    "Walls braced, air moving, and now I know which way to run if I have to. I hope I won't. At least I can work with hotter loads without blowing up the roof.",
                    "Those walls won't brace themselves. I'm still waiting.",
                    "Hoses, metal parts, a drill. And keep your eyes open in Woods and Shoreline: I may need that road one day."
                ),
                Po: new QuestLocale(
                    "Reforço Estrutural",
                    "A fama da minha munição se espalhou, e ontem recebi visita. Três homens educados, de bota limpa. Disseram que o chefe deles cobra parte de tudo o que se produz na região. Respondi que eu só pago cimento. Ficaram um bom tempo olhando pra minha prensa antes de ir embora. Eles vão voltar, então vou reforçar as paredes e refazer a ventilação. Preciso de mangueiras, peças de metal e uma furadeira que não tenha dez anos de obra como a minha. E me acha uma rota de fuga: sai duas vezes por Woods ou Shoreline e me conta como está o caminho.",
                    "Parede escorada, ar circulando, e agora sei pra que lado correr se precisar. Espero que não precise. Pelo menos dá pra trabalhar com carga mais forte sem mandar o telhado pelos ares.",
                    "Parede não se escora sozinha. Continuo esperando.",
                    "Mangueiras, peças de metal e furadeira. E olho aberto em Woods e Shoreline: um dia posso precisar desse caminho."
                ),
                Objectives:
                [
                    Handover(q4Id, 0, [CorrugatedHoseId], 2, true, 0,
                        "Hand over 2 found-in-raid Corrugated hoses",
                        "Entregue 2 Mangueiras corrugadas encontradas em raid"),
                    Handover(q4Id, 1, [MetalSparePartsId], 2, true, 0,
                        "Hand over 2 found-in-raid Metal spare parts",
                        "Entregue 2 Peças sobressalentes de metal encontradas em raid"),
                    Handover(q4Id, 2, [ElectricDrillId], 1, true, 0,
                        "Hand over 1 found-in-raid Electric drill",
                        "Entregue 1 Furadeira elétrica encontrada em raid"),
                    SurviveMap(q4Id, 3, ["Woods", "Shoreline"], 2,
                        "Survive and extract from Woods or Shoreline 2 times",
                        "Sobreviva e extraia de Woods ou Shoreline 2 vezes")
                ]
            ),

            new(
                QuestId: q5Id,
                PreviousQuestId: q4Id,
                MinLevel: 21,
                Act: 2,
                QuestType: QuestTypeEnum.Elimination,
                XpReward: 16500,
                StandingReward: 0.08,
                RoublesReward: 110000,
                StartAmmoBoxes: [Box762x39BpId, Box762x39BpId],
                RewardAmmoBoxes: [Box762x39BpId],
                UnlockTemplates: [],
                En: new QuestLocale(
                    "Penetration Test",
                    "On a building site, nobody trusts a beam because the drawing says it holds. You load it and you watch. Same thing here. I have a 7.62x39 batch with hardened steel cores and, on paper, it goes through Class 4. Paper doesn't shoot back. Take two boxes and use a 7.62x39 weapon on 8 PMCs, the ones wearing real armor. And bring me Eagle powder: if the load is good, I'll need plenty.",
                    "So the numbers hold outside the workshop too. Good. That's the load I'll put my name on. Take another box, on the house.",
                    "Without field data, it's only a guess. And I don't sell guesses.",
                    "Two boxes of BP are on their way to you. 7.62x39 weapons only, or the test is worth nothing."
                ),
                Po: new QuestLocale(
                    "Teste de Penetração",
                    "Em obra, ninguém confia numa viga só porque o projeto diz que aguenta. Você põe carga e observa. Aqui é igual. Tenho um lote de 7.62x39 com núcleo de aço endurecido que, no papel, atravessa Classe 4. Só que papel não atira de volta. Leva duas caixas e usa uma arma 7.62x39 contra 8 PMCs, daqueles com colete de verdade. E me traz pólvora Eagle: se a carga for boa, vou precisar de bastante.",
                    "Então os números valem fora da oficina também. Ótimo. Nesta carga eu assino embaixo. Leva mais uma caixa, por conta da casa.",
                    "Sem dado de campo, é só palpite. E palpite eu não vendo.",
                    "Duas caixas de BP estão a caminho. Só vale arma 7.62x39, senão o teste não serve pra nada."
                ),
                Objectives:
                [
                    KillPmcs(q5Id, 0, null, ["Caliber762x39"], 8,
                        "Eliminate 8 PMCs using 7.62x39mm weapons",
                        "Elimine 8 PMCs usando armas de calibre 7.62x39mm"),
                    Handover(q5Id, 1, [GunpowderEagleId], 2, true, 0,
                        "Hand over 2 found-in-raid Gunpowder \"Eagle\"",
                        "Entregue 2 Pólvoras \"Eagle\" encontradas em raid")
                ]
            ),

            new(
                QuestId: q6Id,
                PreviousQuestId: q5Id,
                MinLevel: 26,
                Act: 2,
                QuestType: QuestTypeEnum.Completion,
                XpReward: 22000,
                StandingReward: 0.09,
                RoublesReward: 140000,
                StartAmmoBoxes: [],
                RewardAmmoBoxes: [],
                UnlockTemplates: [],
                En: new QuestLocale(
                    "Assembly Line",
                    "I can't press every round by hand anymore. My shoulder complains and the orders pile up. I've drawn up a small line: a motor for the press, boards for control, a gauge to check every charge. The parts on my shelf are refurbished. Fine for a hideout, not for something that runs all night. Look around Reserve and Factory, and clear the Scavs while you're there. Some of them have started carrying messages for those men in clean boots.",
                    "The line runs, and it's a beautiful thing to watch. But I have bad news. While I was testing it, someone forced the back door. They didn't touch the money or the ammunition. They took the drawings of the press. I'll deal with that. You keep gaining experience and trading with me, and the third shelf is yours.",
                    "Half a line makes half a cartridge. I need the rest of the parts.",
                    "Motor, boards, gauge. Good condition, please. And watch those Scavs on Reserve and Factory."
                ),
                Po: new QuestLocale(
                    "Linha de Montagem",
                    "Não dá mais pra prensar cartucho por cartucho na mão. O ombro reclama e os pedidos se acumulam. Desenhei uma linha pequena: motor na prensa, placas no controle, manômetro pra conferir cada carga. As peças da minha prateleira são recondicionadas. Servem pra um esconderijo, não pra máquina que roda a noite inteira. Procura em Reserve e Factory, e limpa os Scavs enquanto estiver lá. Alguns deles andam levando recado pra aqueles homens de bota limpa.",
                    "A linha está rodando, e dá gosto de ver. Mas tenho notícia ruim. Enquanto eu testava, arrombaram a porta dos fundos. Não mexeram no dinheiro nem na munição. Levaram os desenhos da prensa. Disso cuido eu. Você, continua ganhando experiência e negociando comigo, que a terceira prateleira é sua.",
                    "Meia linha faz meio cartucho. Preciso do resto das peças.",
                    "Motor, placas e manômetro. Em bom estado, por favor. E cuidado com os Scavs em Reserve e Factory."
                ),
                Objectives:
                [
                    Handover(q6Id, 0, [ElectricMotorId], 1, true, 0,
                        "Hand over 1 found-in-raid Electric motor",
                        "Entregue 1 Motor elétrico encontrado em raid"),
                    Handover(q6Id, 1, [PcbId], 2, true, 0,
                        "Hand over 2 found-in-raid Printed circuit boards",
                        "Entregue 2 Placas de circuito impressas encontradas em raid"),
                    Handover(q6Id, 2, [PressureGaugeId], 1, true, 0,
                        "Hand over 1 found-in-raid Pressure gauge",
                        "Entregue 1 Manômetro encontrado em raid"),
                    KillScavs(q6Id, 3, ["RezervBase", "factory4_day", "factory4_night"], 12,
                        "Eliminate 12 Scavs on Reserve or Factory",
                        "Elimine 12 Scavs em Reserve ou Factory")
                ]
            ),

            // ===================== ACT III: War Engineering (The Specialist) -> LL4 (+0.30 rep, total 0.76) =====================
            new(
                QuestId: q7Id,
                PreviousQuestId: q6Id,
                MinLevel: 30,
                Act: 3,
                QuestType: QuestTypeEnum.PickUp,
                XpReward: 28000,
                StandingReward: 0.10,
                RoublesReward: 175000,
                StartAmmoBoxes: [],
                RewardAmmoBoxes: [],
                UnlockTemplates: [],
                En: new QuestLocale(
                    "Military Specification",
                    "I've been thinking about those drawings. Whoever has them can build the press I had, so I'm going to build a better one. It will hold magnum pressures and tungsten cores, and civilian parts melt at that kind of work. I need military cable, a military power filter and Hawk powder, taken straight from where the army left them. What I sell has passed through too many hands for this. Try Reserve or Lighthouse, and make it out of there twice. I need you alive for the rest.",
                    "Now that's what I call a foundation. Let them copy the old press. This one isn't in any drawing, only in my head.",
                    "The army doesn't leave its good things lying by the door. Try again.",
                    "Cable, filter, Hawk powder. Reserve and Lighthouse are no place for heroes: get in, get out."
                ),
                Po: new QuestLocale(
                    "Especificação Militar",
                    "Andei pensando naqueles desenhos. Quem está com eles consegue montar a prensa que eu tinha, então vou construir uma melhor. Ela vai aguentar pressão de magnum e núcleo de tungstênio, e peça civil derrete nesse serviço. Preciso de cabo militar, um filtro de linha militar e pólvora Hawk, tirados direto de onde o exército deixou. O que eu vendo já passou por mãos demais pra isso. Tenta Reserve ou Lighthouse, e sai de lá com vida duas vezes. Preciso de você pro que vem depois.",
                    "Isto sim é uma fundação. Podem copiar a prensa velha. Esta aqui não está em desenho nenhum, só na minha cabeça.",
                    "O exército não deixa coisa boa na porta. Tenta de novo.",
                    "Cabo, filtro e pólvora Hawk. Reserve e Lighthouse não são lugar pra herói: entra, pega e sai."
                ),
                Objectives:
                [
                    Handover(q7Id, 0, [MilitaryCableId], 2, true, 0,
                        "Hand over 2 found-in-raid Military cables",
                        "Entregue 2 Cabos militares encontrados em raid"),
                    Handover(q7Id, 1, [MilitaryPowerFilterId], 1, true, 0,
                        "Hand over 1 found-in-raid Military power filter",
                        "Entregue 1 Filtro de linha militar encontrado em raid"),
                    Handover(q7Id, 2, [GunpowderHawkId], 2, true, 0,
                        "Hand over 2 found-in-raid Gunpowder \"Hawk\"",
                        "Entregue 2 Pólvoras \"Hawk\" encontradas em raid"),
                    SurviveMap(q7Id, 3, ["RezervBase", "Lighthouse"], 2,
                        "Survive and extract from Reserve or Lighthouse 2 times",
                        "Sobreviva e extraia de Reserve ou Lighthouse 2 vezes")
                ]
            ),

            new(
                QuestId: q8Id,
                PreviousQuestId: q7Id,
                MinLevel: 34,
                Act: 3,
                QuestType: QuestTypeEnum.Elimination,
                XpReward: 35000,
                StandingReward: 0.10,
                RoublesReward: 210000,
                StartAmmoBoxes: [Box762x51M61Id, Box762x51M61Id],
                RewardAmmoBoxes: [Box762x51M61Id],
                UnlockTemplates: [],
                En: new QuestLocale(
                    "Heavy Caliber",
                    "The new press made its first 7.62x51 batch. M61, high pressure. Before I sell a single box, I want to know how it behaves against people who know what they're doing. Take two boxes and use a 7.62x51 weapon on 12 PMCs. Bring me 3 dogtags, level 20 or above. It's not a trophy. Every site keeps a record, and I want to know who the test was against.",
                    "I read the names before filing the tags. It's the least I can do. The batch is approved: no pressure signs, no failures. Take a box. There's one job left, and it isn't about ammunition.",
                    "Experienced people shoot back. Regroup, then finish the test.",
                    "Two boxes of M61 are on their way to you. 7.62x51 weapons only, and mind your shoulder."
                ),
                Po: new QuestLocale(
                    "Calibre Pesado",
                    "A prensa nova fez o primeiro lote de 7.62x51. M61, alta pressão. Antes de vender uma caixa sequer, quero saber como ela se comporta contra gente que sabe o que faz. Leva duas caixas e usa uma arma 7.62x51 contra 12 PMCs. Me traz 3 dogtags de nível 20 ou mais. Não é troféu. Toda obra tem registro, e eu quero saber contra quem foi o teste.",
                    "Li os nomes antes de guardar as dogtags. É o mínimo. O lote está aprovado: sem sinal de excesso de pressão, sem falha. Leva uma caixa. Falta um serviço só, e esse não tem a ver com munição.",
                    "Gente experiente atira de volta. Se reorganiza e termina o teste.",
                    "Duas caixas de M61 estão a caminho. Só vale arma 7.62x51, e cuidado com o ombro."
                ),
                Objectives:
                [
                    KillPmcs(q8Id, 0, null, ["Caliber762x51"], 12,
                        "Eliminate 12 PMCs using 7.62x51mm weapons",
                        "Elimine 12 PMCs usando armas de calibre 7.62x51mm"),
                    Handover(q8Id, 1, dogtagTemplates, 3, true, 20,
                        "Hand over 3 found-in-raid PMC Dogtags (level 20+)",
                        "Entregue 3 Dogtags de PMC encontradas em raid (nível 20+)")
                ]
            ),

            new(
                QuestId: q9Id,
                PreviousQuestId: q8Id,
                MinLevel: 38,
                Act: 3,
                QuestType: QuestTypeEnum.Completion,
                XpReward: 45000,
                StandingReward: 0.10,
                RoublesReward: 250000,
                StartAmmoBoxes: [],
                RewardAmmoBoxes: [Box338ApId, Box50BmgSlapId],
                UnlockTemplates: Quest9UnlockTemplates,
                En: new QuestLocale(
                    "Jeronimo's Masterpiece",
                    "I found out where my drawings went. The man with the clean boots sold copies, and now every boss in Tushonka has one and thinks my work belongs to him. I can't get the paper back. But I can make it worthless, and I can make them think twice. For the first part, I need a Virtex processor and two military corrugated tubes: with those, the new press only answers to me. For the second, take down a boss. Any of them. The others will understand the message.",
                    "It's done. You know, in Motuca my father used to say that a wall is only finished when someone can sleep behind it. Tonight I'll sleep. What I keep in the vault, I don't show to customers. I show it to you. Once you reach my highest loyalty level, those shelves are open to you too.",
                    "A boss never walks alone. Gear up properly and go back.",
                    "Virtex, tubes, and one boss fewer. Don't rush it. Good work never comes from hurrying."
                ),
                Po: new QuestLocale(
                    "Obra-Prima do Jeronimo",
                    "Descobri onde foram parar meus desenhos. O homem da bota limpa vendeu cópias, e agora cada Boss de Tushonka tem uma e acha que o meu trabalho é dele. O papel eu não recupero. Mas posso fazer com que não valha nada, e posso fazer essa gente pensar duas vezes. Pra primeira parte, preciso de um processador Virtex e dois tubos corrugados militares: com eles, a prensa nova só obedece a mim. Pra segunda, derruba um Boss. Qualquer um. Os outros vão entender o recado.",
                    "Está feito. Lá em Motuca, meu pai dizia que parede só está pronta quando alguém consegue dormir atrás dela. Hoje eu durmo. O que guardo no cofre eu não mostro pra cliente. Pra você, mostro. Quando você chegar ao meu nível máximo de lealdade, essas prateleiras também se abrem.",
                    "Boss nunca anda sozinho. Se equipa direito e volta lá.",
                    "Virtex, tubos e um Boss a menos. Sem pressa. Serviço bom não sai correndo."
                ),
                Objectives:
                [
                    KillBoss(q9Id, 0, 1,
                        "Eliminate any Boss on any location",
                        "Elimine qualquer Boss em qualquer mapa"),
                    Handover(q9Id, 1, [VirtexId], 1, true, 0,
                        "Hand over 1 found-in-raid Virtex programmable processor",
                        "Entregue 1 Processador programável Virtex encontrado em raid"),
                    Handover(q9Id, 2, [MilitaryTubeId], 2, true, 0,
                        "Hand over 2 found-in-raid Military corrugated tubes",
                        "Entregue 2 Tubos corrugados militares encontrados em raid")
                ]
            )
        };

        var registered = 0;
        var finalQuestRegistered = false;
        foreach (var def in definitions)
        {
            var (quest, locales) = BuildQuest(traderId, def, actImages[def.Act], unlockOffers);
            var result = customQuestService.CreateQuest(new NewQuestDetails
            {
                NewQuest = quest,
                Locales = locales
            });

            if (result.Success)
            {
                registered++;
                finalQuestRegistered |= def.QuestId == q9Id;
            }
            else
            {
                var errMsg = result.Errors is { Count: > 0 } ? string.Join("; ", result.Errors) : "Unknown error";
                logger.Error($"[Trader Jeronimo] Failed to register quest {def.En.Title} ({def.QuestId}): {errMsg}");
            }
        }

        // Never lock offers behind a quest that failed to register, they would be unobtainable
        var unlockedCount = finalQuestRegistered ? ApplyQuestAssortUnlocks(traderId, q9Id, unlockOffers) : 0;
        logger.Info($"[Trader Jeronimo] Registered {registered}/{definitions.Count} native quests and locked {unlockedCount} top-tier items behind Quest 9 (QuestAssort).");
    }

    private (Quest Quest, Dictionary<string, Dictionary<string, string>> Locales) BuildQuest(
        MongoId traderId,
        QuestDefinition def,
        string imagePath,
        List<UnlockOffer> unlockOffers)
    {
        var qid = def.QuestId;

        var startConditions = new List<QuestCondition>
        {
            new()
            {
                Id = Id($"{qid}_start_lvl"),
                Index = 0,
                CompareMethod = ">=",
                DynamicLocale = false,
                GlobalQuestCounterId = string.Empty,
                VisibilityConditions = [],
                ParentId = string.Empty,
                Value = def.MinLevel,
                ConditionType = "Level"
            }
        };

        if (def.PreviousQuestId is not null)
        {
            startConditions.Add(new QuestCondition
            {
                Id = Id($"{qid}_start_prev"),
                Index = 1,
                DynamicLocale = false,
                GlobalQuestCounterId = string.Empty,
                VisibilityConditions = [],
                ParentId = string.Empty,
                Target = new ListOrT<string>(null, def.PreviousQuestId.Value.ToString()),
                Status = [QuestStatusEnum.Success],
                AvailableAfter = 0,
                Dispersion = 0,
                ConditionType = "Quest"
            });
        }

        var enLocale = new Dictionary<string, string>
        {
            [$"{qid} name"] = def.En.Title,
            [$"{qid} description"] = def.En.Description,
            [$"{qid} successMessageText"] = def.En.Success,
            [$"{qid} failMessageText"] = def.En.Fail,
            [$"{qid} startedMessageText"] = def.En.Started,
            [$"{qid} changeQuestMessageText"] = def.En.Started,
            [$"{qid} acceptPlayerMessage"] = "Let's get it done.",
            [$"{qid} completePlayerMessage"] = "Job's finished.",
            [$"{qid} declinePlayerMessage"] = "Not right now."
        };

        var poLocale = new Dictionary<string, string>
        {
            [$"{qid} name"] = def.Po.Title,
            [$"{qid} description"] = def.Po.Description,
            [$"{qid} successMessageText"] = def.Po.Success,
            [$"{qid} failMessageText"] = def.Po.Fail,
            [$"{qid} startedMessageText"] = def.Po.Started,
            [$"{qid} changeQuestMessageText"] = def.Po.Started,
            [$"{qid} acceptPlayerMessage"] = "Pode deixar comigo.",
            [$"{qid} completePlayerMessage"] = "Serviço concluído.",
            [$"{qid} declinePlayerMessage"] = "Agora não."
        };

        var finishConditions = new List<QuestCondition>();
        foreach (var obj in def.Objectives)
        {
            finishConditions.Add(obj.Condition);
            var condId = obj.Condition.Id.ToString();
            enLocale[condId] = obj.EnText;
            poLocale[condId] = obj.PoText;
        }

        var rewards = BuildSuccessRewards(traderId, def, unlockOffers);

        var quest = new Quest
        {
            Id = qid,
            TraderId = traderId,
            Location = "any",
            Image = imagePath,
            Type = def.QuestType,
            Status = QuestStatusEnum.Locked,
            Side = "Pmc",
            ProgressSource = "eft",
            RankingModes = [],
            GameModes = [],
            ArenaLocations = [],
            CanShowNotificationsInGame = true,
            IsKey = false,
            Restartable = false,
            InstantComplete = false,
            SecretQuest = false,
            Name = $"{qid} name",
            Description = $"{qid} description",
            Note = string.Empty,
            StartedMessageText = $"{qid} startedMessageText",
            SuccessMessageText = $"{qid} successMessageText",
            FailMessageText = $"{qid} failMessageText",
            ChangeQuestMessageText = $"{qid} changeQuestMessageText",
            AcceptPlayerMessage = $"{qid} acceptPlayerMessage",
            CompletePlayerMessage = $"{qid} completePlayerMessage",
            DeclinePlayerMessage = $"{qid} declinePlayerMessage",
            Conditions = new QuestConditionTypes
            {
                AvailableForStart = startConditions,
                AvailableForFinish = finishConditions,
                Fail = []
            },
            Rewards = new Dictionary<string, List<Reward>>
            {
                ["Started"] = BuildAmmoBoxRewards(def.StartAmmoBoxes, $"{def.QuestId}_start_box", 0, false),
                ["Success"] = rewards,
                ["Fail"] = []
            }
        };

        var locales = new Dictionary<string, Dictionary<string, string>>
        {
            ["en"] = enLocale,
            ["po"] = poLocale
        };

        foreach (var localeKey in localeTable.Global.Keys)
        {
            if (!locales.ContainsKey(localeKey))
            {
                locales[localeKey] = enLocale;
            }
        }

        return (quest, locales);
    }

    private List<Reward> BuildSuccessRewards(MongoId traderId, QuestDefinition def, List<UnlockOffer> unlockOffers)
    {
        var rewards = new List<Reward>();
        var idx = 0;

        rewards.Add(new Reward
        {
            Id = Id($"{def.QuestId}_rew_xp"),
            Index = idx++,
            Type = RewardType.Experience,
            Value = def.XpReward
        });

        rewards.Add(new Reward
        {
            Id = Id($"{def.QuestId}_rew_rep"),
            Index = idx++,
            Type = RewardType.TraderStanding,
            Target = traderId.ToString(),
            Value = def.StandingReward
        });

        if (def.RoublesReward > 0)
        {
            var moneyItemId = Id($"{def.QuestId}_rew_rub_item");
            rewards.Add(new Reward
            {
                Id = Id($"{def.QuestId}_rew_rub"),
                Index = idx++,
                Type = RewardType.Item,
                Target = moneyItemId.ToString(),
                Value = def.RoublesReward,
                FindInRaid = true,
                Items =
                [
                    new Item
                    {
                        Id = moneyItemId,
                        Template = RoublesId,
                        Upd = new Upd { StackObjectsCount = def.RoublesReward }
                    }
                ]
            });
        }

        rewards.AddRange(BuildAmmoBoxRewards(def.RewardAmmoBoxes, $"{def.QuestId}_rew_box", idx, true));
        idx = rewards.Count;

        foreach (var unlockTpl in def.UnlockTemplates)
        {
            // Only advertise offers the current configuration actually stocks, at their real loyalty level
            var offerIndex = unlockOffers.FindIndex(o => o.Template == unlockTpl);
            if (offerIndex < 0)
            {
                continue;
            }

            var previewItemId = Id($"{def.QuestId}_rew_unlock_item_{unlockTpl}");
            rewards.Add(new Reward
            {
                Id = Id($"{def.QuestId}_rew_unlock_{unlockTpl}"),
                Index = idx++,
                Type = RewardType.AssortmentUnlock,
                Target = previewItemId.ToString(),
                TraderId = new StringOrInt(traderId.ToString()),
                LoyaltyLevel = unlockOffers[offerIndex].LoyaltyLevel,
                Items =
                [
                    new Item
                    {
                        Id = previewItemId,
                        Template = unlockTpl
                    }
                ]
            });
        }

        return rewards;
    }

    private List<Reward> BuildAmmoBoxRewards(MongoId[] boxTemplates, string seedPrefix, int startIndex, bool foundInRaid)
    {
        var rewards = new List<Reward>();
        for (var i = 0; i < boxTemplates.Length; i++)
        {
            if (!TryCreateFilledAmmoBoxItems(boxTemplates[i], $"{seedPrefix}_{i}", out var boxItems))
            {
                continue;
            }

            rewards.Add(new Reward
            {
                Id = Id($"{seedPrefix}_r_{i}"),
                Index = startIndex + rewards.Count,
                Type = RewardType.Item,
                Target = boxItems[0].Id.ToString(),
                Value = 1,
                FindInRaid = foundInRaid,
                Items = boxItems
            });
        }

        return rewards;
    }

    /// <summary>
    /// Uses data/jeronimo_quest_act{N}.jpg when present, otherwise the shared banner.
    /// </summary>
    private string RegisterActImage(int act, string dataFolderPath)
    {
        var imageFilePath = Path.Combine(dataFolderPath, $"jeronimo_quest_act{act}.jpg");
        if (!File.Exists(imageFilePath))
        {
            return $"{QuestIconRoute}.jpg";
        }

        var route = $"/files/quest/icon/jeronimo_quest_act{act}";
        imageRouter.AddRoute(route, imageFilePath);
        return $"{route}.jpg";
    }

    private List<UnlockOffer> FindUnlockOffers(MongoId traderId, MongoId[] unlockTemplates)
    {
        var offers = new List<UnlockOffer>();
        if (!tradersTable.TryGetValue(traderId, out var trader) || trader.Assort?.Items is null)
        {
            logger.Warning($"[Trader Jeronimo] Cannot resolve QuestAssort offers: trader {traderId} not found.");
            return offers;
        }

        foreach (var tpl in unlockTemplates)
        {
            var rootOffer = trader.Assort.Items.FirstOrDefault(i => i.ParentId == "hideout" && i.Template == tpl);
            if (rootOffer is null)
            {
                logger.Warning($"[Trader Jeronimo] Quest unlock {tpl} is not stocked with the current config, skipping it.");
                continue;
            }

            offers.Add(new UnlockOffer(tpl, rootOffer.Id, trader.Assort.LoyalLevelItems[rootOffer.Id]));
        }

        return offers;
    }

    private int ApplyQuestAssortUnlocks(MongoId traderId, MongoId questId, List<UnlockOffer> unlockOffers)
    {
        // Lowercase key: the server ignores "Success"
        var successLocks = tradersTable[traderId].QuestAssort["success"];
        foreach (var offer in unlockOffers)
        {
            successLocks[offer.OfferId] = questId;
        }

        return unlockOffers.Count;
    }

    private bool TryCreateFilledAmmoBoxItems(MongoId boxTpl, string seedPrefix, out List<Item> items)
    {
        items = [];
        if (!templateTable.Items.TryGetValue(boxTpl, out var boxTemplate))
        {
            return false;
        }

        var slot = boxTemplate.Properties?.StackSlots?.FirstOrDefault();
        var ammoCount = (int)Math.Round(slot?.MaxCount ?? 0);
        var ammoTpl = slot?.Properties?.Filters?.FirstOrDefault()?.Filter?.FirstOrDefault();
        if (ammoCount <= 0 || ammoTpl is null || ammoTpl.Value.IsEmpty)
        {
            return false;
        }

        var rootId = Id($"{seedPrefix}_root");
        var cartId = Id($"{seedPrefix}_cart");

        items.Add(new Item
        {
            Id = rootId,
            Template = boxTpl,
            Upd = new Upd { StackObjectsCount = 1 }
        });

        items.Add(new Item
        {
            Id = cartId,
            Template = ammoTpl.Value,
            ParentId = rootId,
            SlotId = "cartridges",
            Upd = new Upd { StackObjectsCount = ammoCount }
        });

        return true;
    }

    private MongoId[] CollectDogtagTemplates()
    {
        var dogtags = templateTable.Items
            .Where(kv => kv.Value.Parent == BaseClasses.DOGTAGS)
            .Select(kv => kv.Key)
            .OrderBy(id => id.ToString(), StringComparer.Ordinal)
            .ToArray();

        if (dogtags.Length > 0)
        {
            return dogtags;
        }

        // Fallback to classic BEAR & USEC dogtag templates
        return
        [
            new("59f32bb586f774757e1e8442"),
            new("59f32c3b86f77472a31742f0")
        ];
    }

    private static QuestObjective Handover(
        MongoId questId,
        int index,
        MongoId[] templates,
        int count,
        bool onlyFoundInRaid,
        int dogtagLevel,
        string enText,
        string poText)
    {
        var condition = new QuestCondition
        {
            Id = Id($"{questId}_obj_{index}"),
            Index = index,
            DynamicLocale = false,
            GlobalQuestCounterId = string.Empty,
            VisibilityConditions = [],
            ParentId = string.Empty,
            Target = new ListOrT<string>(templates.Select(t => t.ToString()).ToList(), null),
            Value = count,
            OnlyFoundInRaid = onlyFoundInRaid,
            DogtagLevel = dogtagLevel,
            MaxDurability = 100,
            MinDurability = 0,
            IsEncoded = false,
            ConditionType = "HandoverItem"
        };

        return new QuestObjective(condition, enText, poText);
    }

    private static QuestObjective SurviveMap(
        MongoId questId,
        int index,
        string[] locations,
        int count,
        string enText,
        string poText)
    {
        var counterConditions = new List<QuestConditionCounterCondition>
        {
            new()
            {
                Id = Id($"{questId}_obj_{index}_exit"),
                DynamicLocale = false,
                Status = ["Survived"],
                ConditionType = "ExitStatus"
            },
            new()
            {
                Id = Id($"{questId}_obj_{index}_loc"),
                DynamicLocale = false,
                Target = new ListOrT<string>([.. locations], null),
                ConditionType = "Location"
            }
        };

        var condition = new QuestCondition
        {
            Id = Id($"{questId}_obj_{index}"),
            Index = index,
            DynamicLocale = false,
            GlobalQuestCounterId = string.Empty,
            VisibilityConditions = [],
            ParentId = string.Empty,
            Value = count,
            Type = "Completion",
            OneSessionOnly = false,
            IsResetOnConditionFailed = false,
            IsNecessary = false,
            DoNotResetIfCounterCompleted = false,
            CompleteInSeconds = 0,
            ConditionType = "CounterCreator",
            Counter = new QuestConditionCounter
            {
                Id = Id($"{questId}_obj_{index}_cnt").ToString(),
                Conditions = counterConditions
            }
        };

        return new QuestObjective(condition, enText, poText);
    }

    private static QuestObjective KillScavs(
        MongoId questId,
        int index,
        string[]? locations,
        int count,
        string enText,
        string poText)
        => BuildKillObjective(questId, index, "Savage", ScavRoles, locations, count, enText, poText);

    private static QuestObjective KillPmcs(
        MongoId questId,
        int index,
        string[]? locations,
        string[] weaponCalibers,
        int count,
        string enText,
        string poText)
        => BuildKillObjective(questId, index, "AnyPmc", [], locations, count, enText, poText, weaponCalibers);

    private static QuestObjective KillBoss(
        MongoId questId,
        int index,
        int count,
        string enText,
        string poText)
        => BuildKillObjective(questId, index, "Savage", BossRoles, null, count, enText, poText);

    private static QuestObjective BuildKillObjective(
        MongoId questId,
        int index,
        string target,
        List<string> savageRoles,
        string[]? locations,
        int count,
        string enText,
        string poText,
        string[]? weaponCalibers = null)
    {
        var killCondition = new QuestConditionCounterCondition
        {
            Id = Id($"{questId}_obj_{index}_kill"),
            DynamicLocale = false,
            Target = new ListOrT<string>(null, target),
            CompareMethod = ">=",
            Value = 1,
            Weapon = [],
            Distance = new CounterConditionDistance { Value = 0, CompareMethod = ">=" },
            WeaponModsInclusive = [],
            WeaponModsExclusive = [],
            EnemyEquipmentInclusive = [],
            EnemyEquipmentExclusive = [],
            WeaponCaliber = [.. weaponCalibers ?? []],
            SavageRole = [.. savageRoles],
            BodyPart = [],
            Daytime = new DaytimeCounter { From = 0, To = 0 },
            ConditionType = "Kills",
            EnemyHealthEffects = [],
            EnemyHealthBuffs = [],
            ResetOnSessionEnd = false
        };

        var counterConditions = new List<QuestConditionCounterCondition> { killCondition };

        if (locations is { Length: > 0 })
        {
            counterConditions.Add(new QuestConditionCounterCondition
            {
                Id = Id($"{questId}_obj_{index}_loc"),
                DynamicLocale = false,
                Target = new ListOrT<string>([.. locations], null),
                ConditionType = "Location"
            });
        }

        var condition = new QuestCondition
        {
            Id = Id($"{questId}_obj_{index}"),
            Index = index,
            DynamicLocale = false,
            GlobalQuestCounterId = string.Empty,
            VisibilityConditions = [],
            ParentId = string.Empty,
            Value = count,
            Type = "Elimination",
            OneSessionOnly = false,
            IsResetOnConditionFailed = false,
            IsNecessary = false,
            DoNotResetIfCounterCompleted = false,
            CompleteInSeconds = 0,
            ConditionType = "CounterCreator",
            Counter = new QuestConditionCounter
            {
                Id = Id($"{questId}_obj_{index}_cnt").ToString(),
                Conditions = counterConditions
            }
        };

        return new QuestObjective(condition, enText, poText);
    }

    private static MongoId Id(string seed)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"jero_quest_{seed}"));
        var hex = Convert.ToHexStringLower(hash.AsSpan(0, 12));
        return new MongoId(hex);
    }

    private readonly record struct QuestLocale(
        string Title,
        string Description,
        string Success,
        string Fail,
        string Started);

    private readonly record struct UnlockOffer(MongoId Template, MongoId OfferId, int LoyaltyLevel);

    private readonly record struct QuestObjective(
        QuestCondition Condition,
        string EnText,
        string PoText);

    private sealed record QuestDefinition(
        MongoId QuestId,
        MongoId? PreviousQuestId,
        int MinLevel,
        int Act,
        QuestTypeEnum QuestType,
        double XpReward,
        double StandingReward,
        int RoublesReward,
        MongoId[] StartAmmoBoxes,
        MongoId[] RewardAmmoBoxes,
        MongoId[] UnlockTemplates,
        QuestLocale En,
        QuestLocale Po,
        QuestObjective[] Objectives);
}
