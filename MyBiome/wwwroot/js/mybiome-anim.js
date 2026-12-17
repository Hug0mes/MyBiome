/*
 * As animacoes do site.
 *
 * Regra que se seguiu em todas: pouco e curto. Nada se mexe mais do que uns
 * pixeis nem demora mais de meio segundo, tirando a folha, que e o unico
 * gesto que se quer notar. Quem tiver "menos movimento" ligado no sistema
 * nao ve nenhuma.
 */
(function () {
    'use strict';

    var quietoPorFavor = window.matchMedia &&
        window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    // ------------------------------------------------- a folha que cai

    var FOLHAS_NO_MAXIMO = 14;
    var folhasNoAr = 0;

    // Verdes da casa, com um ocre pelo meio para parecer uma folha que cai
    // e nao um simbolo de reciclagem.
    var VERDES = ['#4d7e3e', '#6b9a4e', '#86a85a', '#5f8f49', '#9aae63', '#b0a44f'];

    function entre(min, max) { return min + Math.random() * (max - min); }

    function desenhoDaFolha(cor) {
        return '<svg viewBox="0 0 24 24" width="100%" height="100%" aria-hidden="true">' +
            '<path d="M12 1.5C4.5 7.5 4.5 16.5 12 22.5 19.5 16.5 19.5 7.5 12 1.5Z" fill="' + cor + '"/>' +
            '<path d="M12 3.5V21" stroke="rgba(255,255,255,.45)" stroke-width="1" fill="none"/>' +
            '</svg>';
    }

    function largarFolha(x, y) {
        if (quietoPorFavor || folhasNoAr >= FOLHAS_NO_MAXIMO) { return; }

        var tamanho = entre(15, 24);
        var duracao = entre(2.6, 4.2);
        var queda = window.innerHeight - y + entre(40, 130);
        var amplitude = entre(16, 40);
        var balanco = entre(0.5, 0.9);
        var giro = entre(-240, 240);
        var cor = VERDES[Math.floor(Math.random() * VERDES.length)];

        var folha = document.createElement('div');
        folha.className = 'folha';
        folha.style.left = (x - tamanho / 2) + 'px';
        folha.style.top = (y - tamanho / 2) + 'px';
        folha.style.width = tamanho + 'px';
        folha.style.height = tamanho + 'px';
        folha.style.setProperty('--t', duracao + 's');
        folha.style.setProperty('--queda', queda + 'px');
        folha.style.setProperty('--amplitude', amplitude + 'px');
        folha.style.setProperty('--balanco', balanco + 's');
        folha.style.setProperty('--giro', giro + 'deg');

        var dentro = document.createElement('i');
        dentro.innerHTML = desenhoDaFolha(cor);

        // Comecar o balanco a meio faz com que duas folhas largadas ao mesmo
        // tempo nao andem em sincronia, que e o que denuncia o truque.
        dentro.style.animationDelay = '-' + entre(0, balanco).toFixed(2) + 's';

        folha.appendChild(dentro);
        document.body.appendChild(folha);
        folhasNoAr++;

        window.setTimeout(function () {
            folha.remove();
            folhasNoAr--;
        }, duracao * 1000 + 120);
    }

    document.addEventListener('click', function (e) {
        // Com o rato da-se sempre pelas coordenadas; o teclado (Enter num
        // botao) chega aqui com 0,0 e nao deve largar folha nenhuma.
        if (!e.clientX && !e.clientY) { return; }

        largarFolha(e.clientX, e.clientY);
    }, { passive: true });

    // ------------------------------------- aparecer ao entrar no ecra

    function ligarRevelacoes() {
        var alvos = [].slice.call(document.querySelectorAll('.reveal'));

        if (!alvos.length) { return; }

        if (quietoPorFavor) {
            alvos.forEach(function (a) { a.classList.add('visivel'); });
            return;
        }

        // Isto esconde conteudo ate a animacao correr, por isso tem de correr
        // sempre. Comecou por ser um IntersectionObserver e nao chegava: num
        // salto instantaneo para o fundo da pagina os elementos passam de
        // "ainda nao entrou" a "ja saiu por cima" sem nunca intersectarem, e
        // ficavam invisiveis para sempre. Era o que se via no telemovel, na
        // seccao antes do rodape.
        //
        // Uma passagem simples a cada scroll resolve: olha-se para o que
        // falta e mostra-se tudo o que ja nao esta abaixo da dobra, tenha
        // passado por la devagar ou de um salto.
        var porMostrar = alvos;
        var ultima = 0;

        function passar() {
            ultima = Date.now();

            var dobra = window.innerHeight * 0.92;
            var sobram = [];

            porMostrar.forEach(function (elemento) {
                if (elemento.getBoundingClientRect().top > dobra) {
                    sobram.push(elemento);
                    return;
                }

                // Um pequeno desfasamento entre vizinhos, para entrarem em
                // cascata em vez de todos ao mesmo tempo.
                var atraso = parseInt(elemento.getAttribute('data-atraso') || '0', 10);

                window.setTimeout(function () {
                    elemento.classList.add('visivel');
                }, atraso);
            });

            porMostrar = sobram;

            if (!porMostrar.length) {
                window.removeEventListener('scroll', agendar);
                window.removeEventListener('resize', agendar);
            }
        }

        // Travao a tempo e nao por requestAnimationFrame: o rAF nao corre em
        // separadores em segundo plano, e um separador que volta a frente
        // ficava com o texto escondido. Sao meia duzia de rectangulos a
        // medir, nao vale a pena mais do que isto.
        function agendar() {
            if (Date.now() - ultima < 80) { return; }

            passar();
        }

        window.addEventListener('scroll', agendar, { passive: true });
        window.addEventListener('resize', agendar);

        passar();
    }

    // ------------------------------------- botoes que sao mesmo botoes

    // Ha controlos no tema escritos como <a>: a pesquisa, o menu de
    // telemovel, as setas do carrossel. Tinham href="#", que saltava para o
    // topo da pagina antes de fazerem o que fazem. Tirado o href deixam de
    // responder ao teclado, e e isso que se devolve aqui.
    function ligarBotoesFalsos() {
        document.addEventListener('keydown', function (e) {
            if (e.key !== 'Enter' && e.key !== ' ' && e.key !== 'Spacebar') { return; }

            var alvo = e.target;

            if (!alvo || alvo.getAttribute('role') !== 'button' || alvo.tagName !== 'A') { return; }

            e.preventDefault();
            alvo.click();
        });
    }

    // --------------------------------------------------- voltar ao topo

    function ligarBotaoDoTopo() {
        var botao = document.querySelector('.ao-topo');

        if (!botao) { return; }

        function ver() {
            botao.classList.toggle('visivel', window.scrollY > 600);
        }

        window.addEventListener('scroll', ver, { passive: true });
        ver();

        botao.addEventListener('click', function () {
            window.scrollTo({
                top: 0,
                behavior: quietoPorFavor ? 'auto' : 'smooth'
            });
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        ligarRevelacoes();
        ligarBotoesFalsos();
        ligarBotaoDoTopo();
    });
})();
