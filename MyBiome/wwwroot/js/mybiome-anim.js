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
        var alvos = document.querySelectorAll('.reveal');

        if (!alvos.length) { return; }

        if (quietoPorFavor || !('IntersectionObserver' in window)) {
            alvos.forEach(function (a) { a.classList.add('visivel'); });
            return;
        }

        var observador = new IntersectionObserver(function (entradas) {
            entradas.forEach(function (entrada) {
                if (!entrada.isIntersecting) { return; }

                // Um pequeno desfasamento entre vizinhos, para entrarem em
                // cascata em vez de todos ao mesmo tempo.
                var atraso = parseInt(entrada.target.getAttribute('data-atraso') || '0', 10);

                window.setTimeout(function () {
                    entrada.target.classList.add('visivel');
                }, atraso);

                observador.unobserve(entrada.target);
            });
        }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });

        alvos.forEach(function (a) { observador.observe(a); });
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
        ligarBotaoDoTopo();
    });
})();
