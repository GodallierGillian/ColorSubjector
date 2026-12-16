using System.Net;
using System.Text;
using ColorSubjector.Colors;

namespace ColorSubjector.Rendering;

/// <summary>
/// Construit le HTML affiché dans la WebView de DevToys.
/// <para>
/// DevToys insère ce HTML via <c>body.innerHTML</c> dans une iframe : les balises &lt;script&gt; ne sont donc
/// PAS exécutées. Toute l'interactivité passe par des gestionnaires inline (onclick / onchange) posés sur
/// l'élément racine, qui délèguent selon les attributs <c>data-copy</c> (copier) et <c>data-use</c>
/// (utiliser comme couleur de base, en écrivant dans le champ « Couleur » de DevToys).
/// </para>
/// </summary>
public static class HtmlRenderer
{
    // Fonctions communes aux deux gestionnaires (aucun guillemet double : le code est placé dans un attribut).
    private const string JsHelpers =
        "var R=document.getElementById('cs-root');" +
        "var toast=function(m){var s=document.getElementById('cs-toast');if(!s)return;s.textContent=m;s.className='show';" +
        "clearTimeout(window.__cst);window.__cst=setTimeout(function(){s.className='';},1800);};" +
        "var copy=function(v){var ok=false;try{var t=document.createElement('textarea');t.value=v;t.setAttribute('readonly','');" +
        "t.style.position='fixed';t.style.top='-1000px';document.body.appendChild(t);t.select();ok=document.execCommand('copy');t.remove();}catch(x){}" +
        "if(!ok){try{navigator.clipboard.writeText(v);ok=true;}catch(x){}}toast(ok?'Copié : '+v:'Copie impossible : '+v);return ok;};" +
        "var use=function(v){var f=null;try{var d=window.parent.document;var cur=R.getAttribute('data-cur');" +
        "var l=d.querySelectorAll('input,textarea');for(var i=0;i<l.length;i++){if(!l[i].readOnly&&l[i].value===cur){f=l[i];break;}}}catch(x){}" +
        "if(!f){if(copy(v)){toast(v+' copié : collez-le dans le champ Couleur');}return;}" +
        "var W=f.ownerDocument.defaultView;f.focus();f.value=v;" +
        "f.dispatchEvent(new W.Event('input',{bubbles:true}));f.dispatchEvent(new W.Event('change',{bubbles:true}));};";

    private const string JsClick =
        JsHelpers +
        "var e=event.target;if(!e||!e.closest)return;" +
        "var u=e.closest('[data-use]');if(u){event.stopPropagation();use(u.getAttribute('data-use'));return;}" +
        "var c=e.closest('[data-copy]');if(c){copy(c.getAttribute('data-copy'));}";

    private const string JsChange =
        JsHelpers +
        "var e=event.target;if(e&&e.type==='color'){use(e.value);}";

    public static string Render(Rgba color, Palette palette, string currentInputText, bool darkTheme)
    {
        var sb = new StringBuilder(64 * 1024);
        sb.Append("<style>").Append(Css(darkTheme)).Append("</style>");
        sb.Append($"<div id=\"cs-root\" data-cur=\"{Attr(currentInputText)}\" onclick=\"{Attr(JsClick)}\" onchange=\"{Attr(JsChange)}\">");

        Hero(sb, color, palette);
        ScaleSection(sb, palette);
        VariantsSection(sb, palette);
        HarmoniesSection(sb, palette);
        WebSection(sb, palette);

        sb.Append("<p class=\"foot\">Astuce : cliquez sur une couleur pour copier son code HEX, ou sur ↺ pour en faire la nouvelle couleur de base. " +
                  "Nuances et harmonies sont calculées en OKLCH (espace perceptuel), contrastes selon WCAG 2.2.</p>");
        sb.Append("<div id=\"cs-toast\"></div>");
        sb.Append("</div>");
        return sb.ToString();
    }

    public static string RenderEmpty(bool darkTheme, string message)
        => $"<style>{Css(darkTheme)}</style><div id=\"cs-root\"><div class=\"empty\">{Html(message)}</div></div>";

    // ---------------------------------------------------------------- Sections

    private static void Hero(StringBuilder sb, Rgba color, Palette palette)
    {
        Rgba opaque = palette.Base;
        Rgba text = ColorMath.BestTextColor(color);
        double vsWhite = ColorMath.ContrastRatio(Rgba.White, color);
        double vsBlack = ColorMath.ContrastRatio(Rgba.Black, color);
        string css = ColorFormatter.CssHex(color);

        sb.Append("<section class=\"hero\">");
        sb.Append($"<div class=\"big checker\" data-copy=\"{Attr(css)}\" title=\"Copier {Attr(css)}\">");
        sb.Append($"<div class=\"big-fill\" style=\"background:{Rgb(color)};color:{text.Hex}\">");
        sb.Append($"<span class=\"big-hex\">{Html(css)}</span>");
        sb.Append($"<span class=\"big-sub\">{Html(ColorFormatter.Oklch(color))}</span>");
        sb.Append("</div></div>");

        sb.Append("<div class=\"hero-info\">");
        sb.Append($"<label class=\"picker\"><input type=\"color\" value=\"{opaque.Hex}\"><span>Ouvrir le sélecteur de couleur…</span></label>");
        sb.Append("<div class=\"contrast-pair\">");
        ContrastChip(sb, "Texte blanc", Rgba.White, color, vsWhite);
        ContrastChip(sb, "Texte noir", Rgba.Black, color, vsBlack);
        sb.Append("</div>");
        sb.Append($"<p class=\"muted small\">Sur cette couleur, utilisez du texte <b>{(text == Rgba.White ? "blanc" : "noir")}</b>. ");
        sb.Append($"Luminance relative : {ColorFormatter.N(ColorMath.RelativeLuminance(color), 3)}.");
        if (color.HasAlpha)
            sb.Append(" Couleur semi-transparente : les contrastes sont calculés sur fond blanc.");

        sb.Append("</p></div></section>");
    }

    private static void ContrastChip(StringBuilder sb, string label, Rgba fg, Rgba bg, double ratio)
    {
        string grade = ratio >= 7 ? "AAA" : ratio >= 4.5 ? "AA" : ratio >= 3 ? "AA grand" : "Échec";
        string cls = ratio >= 4.5 ? "ok" : ratio >= 3 ? "warn" : "ko";
        sb.Append("<div class=\"cchip\">");
        sb.Append($"<span class=\"cchip-sample\" style=\"background:{Rgb(bg)};color:{fg.Hex}\">Aa</span>");
        sb.Append($"<span><b>{ColorFormatter.N(ratio, 2)} : 1</b><br><span class=\"muted small\">{Html(label)}</span></span>");
        sb.Append($"<span class=\"badge {cls}\">{grade}</span>");
        sb.Append("</div>");
    }

    private static void ScaleSection(StringBuilder sb, Palette p)
    {
        sb.Append("<h2>Nuances</h2>");
        sb.Append("<p class=\"muted\">Échelle 50 → 950 façon Tailwind, construite autour de votre couleur (marquée ●). " +
                  "Les pastilles indiquent le contraste d'un texte blanc / noir posé dessus.</p>");
        sb.Append("<div class=\"scale\">");
        foreach (Swatch s in p.Scale)
        {
            Rgba text = ColorMath.BestTextColor(s.Color);
            double w = ColorMath.ContrastRatio(Rgba.White, s.Color);
            double b = ColorMath.ContrastRatio(Rgba.Black, s.Color);
            sb.Append($"<div class=\"sw tall{(s.IsBase ? " base" : "")}\" data-copy=\"{s.Color.Hex}\" title=\"Copier {s.Color.Hex}\" style=\"background:{s.Color.Hex};color:{text.Hex}\">");
            sb.Append($"<span class=\"lbl\">{(s.IsBase ? "● " : "")}{s.Label}</span>");
            sb.Append($"<span class=\"hex\">{s.Color.Hex}</span>");
            sb.Append("<span class=\"ratios\">");
            sb.Append($"<span style=\"color:#fff\" class=\"{(w >= 4.5 ? "" : "dim")}\">{ColorFormatter.N(w, 1)}</span>");
            sb.Append($"<span style=\"color:#000\" class=\"{(b >= 4.5 ? "" : "dim")}\">{ColorFormatter.N(b, 1)}</span>");
            sb.Append("</span>");
            UseButton(sb, s.Color);
            sb.Append("</div>");
        }

        sb.Append("</div>");
    }

    private static void VariantsSection(StringBuilder sb, Palette p)
    {
        sb.Append("<h2>Variantes</h2>");
        sb.Append("<p class=\"muted\">Mélanges classiques de la couleur avec du blanc (teintes), du noir (ombres) et du gris (tons), de 10 % à 90 %.</p>");
        VariantRow(sb, "Teintes", p.Tints);
        VariantRow(sb, "Ombres", p.Shades);
        VariantRow(sb, "Tons", p.Tones);
    }

    private static void VariantRow(StringBuilder sb, string title, IReadOnlyList<Swatch> swatches)
    {
        sb.Append($"<div class=\"vrow\"><span class=\"vtitle\">{Html(title)}</span><div class=\"vstrip\">");
        foreach (Swatch s in swatches)
        {
            Rgba text = ColorMath.BestTextColor(s.Color);
            sb.Append($"<div class=\"sw small\" data-copy=\"{s.Color.Hex}\" title=\"{Attr(s.Label)} - copier {s.Color.Hex}\" style=\"background:{s.Color.Hex};color:{text.Hex}\">");
            sb.Append($"<span class=\"hex\">{s.Color.Hex}</span>");
            UseButton(sb, s.Color);
            sb.Append("</div>");
        }

        sb.Append("</div></div>");
    }

    private static void HarmoniesSection(StringBuilder sb, Palette p)
    {
        sb.Append("<h2>Harmonies</h2>");
        if (p.IsNearlyNeutral)
        {
            sb.Append("<p class=\"note\">Votre couleur est presque neutre (gris) : les harmonies reposent sur la teinte et seront donc très proches les unes des autres. " +
                      "Essayez une couleur plus saturée, ou utilisez plutôt la palette web ci-dessous (l'accent y est automatiquement coloré).</p>");
        }

        sb.Append("<div class=\"harmonies\">");
        foreach (Harmony h in p.Harmonies)
        {
            sb.Append("<div class=\"card\">");
            sb.Append($"<div class=\"card-title\">{Html(h.Name)}</div>");
            sb.Append("<div class=\"hstrip\">");
            foreach (Swatch s in h.Colors)
            {
                Rgba text = ColorMath.BestTextColor(s.Color);
                sb.Append($"<div class=\"sw mid{(s.IsBase ? " base" : "")}\" data-copy=\"{s.Color.Hex}\" title=\"Copier {s.Color.Hex}\" style=\"background:{s.Color.Hex};color:{text.Hex}\">");
                sb.Append($"<span class=\"lbl\">{Html(s.Label)}</span><span class=\"hex\">{s.Color.Hex}</span>");
                UseButton(sb, s.Color);
                sb.Append("</div>");
            }

            sb.Append("</div>");
            sb.Append($"<p class=\"muted small\">{Html(h.Description)}</p>");
            sb.Append("</div>");
        }

        sb.Append("</div>");
    }

    private static void WebSection(StringBuilder sb, Palette p)
    {
        sb.Append("<h2>Palette pour site web</h2>");
        sb.Append("<p class=\"muted\">Une proposition complète de rôles (fond, texte, primaire, secondaire = analogue +35°, accent = complémentaire, " +
                  "états) en thème clair et sombre. Les couleurs sont ajustées automatiquement pour respecter les contrastes WCAG. " +
                  "Le code correspondant est dans « Export de la palette ».</p>");
        sb.Append("<div class=\"themes\">");
        Theme(sb, "Thème clair", p.Light);
        Theme(sb, "Thème sombre", p.Dark);
        sb.Append("</div>");
    }

    private static void Theme(StringBuilder sb, string title, WebTheme t)
    {
        sb.Append("<div class=\"theme\">");
        sb.Append($"<div class=\"card-title\">{Html(title)}</div>");
        if (t.PrimaryAdjusted)
        {
            sb.Append("<p class=\"note small\">La couleur primaire a été " + (t.IsDark ? "éclaircie" : "assombrie") +
                      " pour rester visible sur le fond (contraste ≥ 3:1).</p>");
        }

        Mockup(sb, t);

        sb.Append("<div class=\"roles\">");
        foreach ((string _, string label, Rgba c) in t.Roles)
        {
            sb.Append($"<div class=\"role\" data-copy=\"{c.Hex}\" title=\"Copier {c.Hex}\">");
            sb.Append($"<span class=\"dot\" style=\"background:{c.Hex}\"></span>");
            sb.Append($"<span class=\"role-txt\"><span class=\"small\">{Html(label)}</span><span class=\"mono small muted\">{c.Hex}</span></span>");
            sb.Append("</div>");
        }

        sb.Append("</div>");

        sb.Append("<table class=\"checks\"><thead><tr><th>Contraste</th><th></th><th>Ratio</th><th>WCAG</th></tr></thead><tbody>");
        foreach (ContrastCheck c in t.Checks)
        {
            string cls = c.Passes ? "ok" : c.Ratio >= 3 ? "warn" : "ko";
            sb.Append("<tr>");
            sb.Append($"<td>{Html(c.Label)}</td>");
            sb.Append($"<td><span class=\"cchip-sample tiny\" style=\"background:{c.Background.Hex};color:{c.Foreground.Hex}\">Aa</span></td>");
            sb.Append($"<td class=\"mono\">{ColorFormatter.N(c.Ratio, 2)}</td>");
            sb.Append($"<td><span class=\"badge {cls}\">{Html(c.Grade)}</span></td>");
            sb.Append("</tr>");
        }

        sb.Append("</tbody></table>");
        sb.Append("</div>");
    }

    private static void Mockup(StringBuilder sb, WebTheme t)
    {
        sb.Append("<div class=\"mock\" style=\"");
        sb.Append($"--bg:{t.Background.Hex};--surface:{t.Surface.Hex};--border:{t.Border.Hex};--text:{t.Text.Hex};--muted:{t.TextMuted.Hex};");
        sb.Append($"--primary:{t.Primary.Hex};--primary-hover:{t.PrimaryHover.Hex};--on-primary:{t.OnPrimary.Hex};");
        sb.Append($"--secondary:{t.Secondary.Hex};--on-secondary:{t.OnSecondary.Hex};--accent:{t.Accent.Hex};--on-accent:{t.OnAccent.Hex};");
        sb.Append($"--link:{t.Link.Hex};--success:{t.Success.Hex};--warning:{t.Warning.Hex};--danger:{t.Danger.Hex};--info:{t.Info.Hex}");
        sb.Append("\">");
        sb.Append("<div class=\"m-nav\"><span class=\"m-logo\"><span class=\"m-logo-dot\"></span>MonSite</span>");
        sb.Append("<span class=\"m-links\"><span>Accueil</span><span>Produits</span><span>Contact</span></span>");
        sb.Append("<span class=\"m-btn sm\">Connexion</span></div>");
        sb.Append("<div class=\"m-hero\"><span class=\"m-badge\">Nouveau</span>");
        sb.Append("<div class=\"m-h\">Un titre qui accroche</div>");
        sb.Append("<p class=\"m-p\">Un paragraphe de texte courant pour juger la lisibilité, avec <span class=\"m-link\">un lien</span> au milieu de la phrase.</p>");
        sb.Append("<div class=\"m-actions\"><span class=\"m-btn\">Commencer</span><span class=\"m-btn2\">Secondaire</span><span class=\"m-btn3\">En savoir plus</span></div></div>");
        sb.Append("<div class=\"m-cards\">");
        sb.Append("<div class=\"m-card\"><div class=\"m-card-t\">Carte</div><div class=\"m-muted\">Texte secondaire sur une surface.</div></div>");
        sb.Append("<div class=\"m-card\"><div class=\"m-card-t\">Statistique</div><div class=\"m-stat\">+42 %</div></div>");
        sb.Append("</div>");
        sb.Append("<div class=\"m-alerts\"><span class=\"m-alert\" style=\"--a:var(--success)\">Succès</span>");
        sb.Append("<span class=\"m-alert\" style=\"--a:var(--warning)\">Attention</span>");
        sb.Append("<span class=\"m-alert\" style=\"--a:var(--danger)\">Erreur</span>");
        sb.Append("<span class=\"m-alert\" style=\"--a:var(--info)\">Info</span></div>");
        sb.Append("</div>");
    }

    private static void UseButton(StringBuilder sb, Rgba c)
        => sb.Append($"<span class=\"use\" data-use=\"{c.Hex}\" title=\"Utiliser {c.Hex} comme couleur de base\">↺</span>");

    // ---------------------------------------------------------------- CSS

    private static string Css(bool dark)
    {
        string fg = dark ? "#f3f3f3" : "#1b1b1b";
        string muted = dark ? "#a9a9a9" : "#616161";
        string card = dark ? "rgba(255,255,255,0.045)" : "rgba(0,0,0,0.028)";
        string line = dark ? "rgba(255,255,255,0.09)" : "rgba(0,0,0,0.09)";
        string note = dark ? "rgba(255,196,0,0.10)" : "rgba(255,170,0,0.12)";
        string checkA = dark ? "#3a3a3a" : "#e6e6e6";
        string checkB = dark ? "#2a2a2a" : "#ffffff";
        string okFg = dark ? "#5ee39a" : "#0b7a3e";
        string warnFg = dark ? "#ffc65c" : "#8a5a00";
        string koFg = dark ? "#ff8a8a" : "#b3261e";
        string toastBg = dark ? "#f3f3f3" : "#1f1f1f";
        string toastFg = dark ? "#1f1f1f" : "#ffffff";

        return $$"""
            html,body{margin:0;padding:0;background:transparent;}
            #cs-root{--fg:{{fg}};--muted:{{muted}};--card:{{card}};--line:{{line}};--note:{{note}};
              color:var(--fg);font-family:'Segoe UI Variable Text','Segoe UI',system-ui,-apple-system,sans-serif;font-size:13px;line-height:1.45;
              padding:14px 16px 40px;box-sizing:border-box;-webkit-user-select:none;user-select:none;}
            #cs-root *{box-sizing:border-box;}
            h2{font-size:15px;font-weight:600;margin:22px 0 4px;}
            p{margin:0 0 10px;}
            .muted{color:var(--muted);} .small{font-size:12px;} .mono{font-family:'Cascadia Mono',Consolas,monospace;}
            .note{background:var(--note);border-radius:6px;padding:6px 10px;}
            .empty{padding:40px;text-align:center;color:var(--muted);font-size:14px;}
            .foot{margin-top:24px;color:var(--muted);font-size:12px;}

            .checker{background-color:{{checkB}};background-image:linear-gradient(45deg,{{checkA}} 25%,transparent 25%),linear-gradient(-45deg,{{checkA}} 25%,transparent 25%),linear-gradient(45deg,transparent 75%,{{checkA}} 75%),linear-gradient(-45deg,transparent 75%,{{checkA}} 75%);
              background-size:16px 16px;background-position:0 0,0 8px,8px -8px,-8px 0;}

            .hero{display:flex;gap:16px;flex-wrap:wrap;align-items:stretch;}
            .big{flex:1 1 260px;min-height:150px;border-radius:10px;overflow:hidden;cursor:pointer;border:1px solid var(--line);}
            .big-fill{height:100%;min-height:150px;display:flex;flex-direction:column;justify-content:flex-end;padding:14px 16px;}
            .big-hex{font-size:26px;font-weight:600;font-family:'Cascadia Mono',Consolas,monospace;}
            .big-sub{font-size:12px;opacity:.85;font-family:'Cascadia Mono',Consolas,monospace;}
            .hero-info{flex:1 1 260px;display:flex;flex-direction:column;gap:10px;}
            .picker{display:flex;align-items:center;gap:10px;background:var(--card);border:1px solid var(--line);border-radius:8px;padding:8px 10px;cursor:pointer;}
            .picker input{width:42px;height:30px;border:none;padding:0;background:none;cursor:pointer;}
            .contrast-pair{display:flex;gap:10px;flex-wrap:wrap;}
            .cchip{flex:1 1 150px;display:flex;align-items:center;gap:10px;background:var(--card);border:1px solid var(--line);border-radius:8px;padding:8px 10px;}
            .cchip-sample{display:inline-flex;align-items:center;justify-content:center;width:38px;height:30px;border-radius:6px;font-weight:600;font-size:15px;border:1px solid var(--line);}
            .cchip-sample.tiny{width:30px;height:22px;font-size:12px;}
            .badge{margin-left:auto;font-size:11px;font-weight:600;border-radius:999px;padding:2px 8px;white-space:nowrap;}
            .badge.ok{background:rgba(16,160,80,.18);color:{{okFg}};}
            .badge.warn{background:rgba(230,150,0,.2);color:{{warnFg}};}
            .badge.ko{background:rgba(220,40,40,.18);color:{{koFg}};}

            .sw{position:relative;cursor:pointer;display:flex;flex-direction:column;justify-content:flex-end;border-radius:8px;padding:6px 8px;transition:transform .08s ease;}
            .sw:hover{transform:translateY(-2px);box-shadow:0 4px 12px rgba(0,0,0,.18);}
            .sw .lbl{font-size:11px;font-weight:600;opacity:.9;}
            .sw .hex{font-family:'Cascadia Mono',Consolas,monospace;font-size:11px;}
            .sw .use{position:absolute;top:4px;right:6px;font-size:13px;line-height:1;opacity:0;padding:2px 4px;border-radius:4px;background:rgba(127,127,127,.25);}
            .sw:hover .use{opacity:.95;} .sw .use:hover{background:rgba(127,127,127,.5);}
            .sw.base{outline:2px solid var(--fg);outline-offset:2px;}
            .scale{display:grid;grid-template-columns:repeat(11,minmax(0,1fr));gap:6px;}
            .sw.tall{height:104px;}
            .ratios{display:flex;gap:6px;font-size:10px;font-weight:600;margin-top:2px;}
            .ratios .dim{opacity:.45;text-decoration:line-through;}
            @media (max-width:760px){.scale{grid-template-columns:repeat(6,minmax(0,1fr));} }

            .vrow{display:flex;align-items:center;gap:10px;margin-bottom:6px;}
            .vtitle{width:62px;flex:none;color:var(--muted);font-size:12px;}
            .vstrip{flex:1;display:grid;grid-template-columns:repeat(9,minmax(0,1fr));gap:4px;}
            .sw.small{height:44px;padding:4px 6px;border-radius:6px;} .sw.small .hex{font-size:10px;}

            .harmonies{display:grid;grid-template-columns:repeat(auto-fill,minmax(280px,1fr));gap:10px;}
            .card,.theme{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:10px 12px;}
            .card-title{font-weight:600;margin-bottom:8px;}
            .hstrip{display:flex;gap:6px;margin-bottom:8px;}
            .hstrip .sw{flex:1 1 0;min-width:0;overflow:hidden;}
            .hstrip .sw .hex,.hstrip .sw .lbl{white-space:nowrap;overflow:hidden;text-overflow:ellipsis;}
            .sw.mid{height:64px;}

            .themes{display:grid;grid-template-columns:repeat(auto-fit,minmax(340px,1fr));gap:12px;}
            .roles{display:grid;grid-template-columns:repeat(auto-fill,minmax(150px,1fr));gap:6px;margin:10px 0;}
            .role{display:flex;align-items:center;gap:8px;padding:4px 6px;border-radius:6px;cursor:pointer;}
            .role:hover{background:var(--line);}
            .role .dot{width:22px;height:22px;border-radius:6px;flex:none;border:1px solid var(--line);}
            .role-txt{display:flex;flex-direction:column;line-height:1.2;}
            table.checks{width:100%;border-collapse:collapse;font-size:12px;color:var(--fg);font-family:inherit;}
            .checks th{text-align:left;color:var(--muted);font-weight:500;padding:4px 6px;border-bottom:1px solid var(--line);}
            .checks td{color:var(--fg);padding:4px 6px;border-bottom:1px solid var(--line);}
            .checks td .badge{margin-left:0;}

            .mock{background:var(--bg);color:var(--text);border:1px solid var(--border);border-radius:10px;overflow:hidden;font-size:12px;}
            .m-nav{display:flex;align-items:center;gap:12px;padding:10px 12px;background:var(--surface);border-bottom:1px solid var(--border);}
            .m-logo{display:flex;align-items:center;gap:6px;font-weight:700;}
            .m-logo-dot{width:14px;height:14px;border-radius:4px;background:var(--primary);}
            .m-links{display:flex;gap:10px;color:var(--muted);flex:1;}
            .m-hero{padding:16px 14px 8px;}
            .m-badge{display:inline-block;background:var(--accent);color:var(--on-accent);font-size:10px;font-weight:700;border-radius:999px;padding:2px 8px;margin-bottom:6px;}
            .m-h{font-size:19px;font-weight:700;margin-bottom:4px;}
            .m-p{color:var(--text);margin:0 0 10px;}
            .m-link{color:var(--link);text-decoration:underline;}
            .m-actions{display:flex;gap:8px;flex-wrap:wrap;}
            .m-btn,.m-btn2,.m-btn3{display:inline-block;border-radius:6px;padding:6px 12px;font-weight:600;cursor:default;}
            .m-btn{background:var(--primary);color:var(--on-primary);} .m-btn:hover{background:var(--primary-hover);}
            .m-btn.sm{padding:4px 10px;}
            .m-btn2{background:var(--secondary);color:var(--on-secondary);}
            .m-btn3{border:1px solid var(--border);color:var(--text);background:var(--bg);}
            .m-cards{display:grid;grid-template-columns:1fr 1fr;gap:8px;padding:8px 14px;}
            .m-card{background:var(--surface);border:1px solid var(--border);border-radius:8px;padding:8px 10px;}
            .m-card-t{font-weight:600;margin-bottom:2px;}
            .m-muted{color:var(--muted);}
            .m-stat{font-size:18px;font-weight:700;color:var(--accent);}
            .m-alerts{display:flex;gap:6px;flex-wrap:wrap;padding:6px 14px 14px;}
            .m-alert{border-left:3px solid var(--a);background:color-mix(in srgb,var(--a) 14%,var(--bg));color:var(--text);padding:3px 8px;border-radius:4px;}

            #cs-toast{position:fixed;left:50%;bottom:14px;transform:translateX(-50%) translateY(20px);opacity:0;pointer-events:none;
              background:{{toastBg}};color:{{toastFg}};padding:7px 14px;border-radius:8px;font-size:12px;
              box-shadow:0 6px 20px rgba(0,0,0,.25);transition:opacity .15s ease,transform .15s ease;}
            #cs-toast.show{opacity:1;transform:translateX(-50%) translateY(0);}
            """;
    }

    // ---------------------------------------------------------------- Utilitaires

    private static string Rgb(Rgba c)
        => c.HasAlpha ? $"rgba({c.R8},{c.G8},{c.B8},{ColorFormatter.N(c.A, 3)})" : c.Hex;

    private static string Html(string s) => WebUtility.HtmlEncode(s);

    private static string Attr(string s) => WebUtility.HtmlEncode(s);
}
