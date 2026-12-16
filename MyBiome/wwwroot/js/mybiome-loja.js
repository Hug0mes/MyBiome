/*
 * Carrinho e favoritos sem recarregar a pagina.
 *
 * Os formularios continuam a ser formularios: quem nao tiver JavaScript
 * carrega no botao e o pedido vai na mesma, com redireccionamento. Isto
 * apanha o submit antes disso, manda o mesmo pedido por fetch e escreve a
 * resposta na pagina.
 */
(function () {
    'use strict';

    function aviso(tipo, mensagem) {
        if (!mensagem) { return; }

        if (typeof toastr === 'undefined') {
            return;
        }

        if (tipo === 'erro') { toastr.error(mensagem); }
        else if (tipo === 'aviso') { toastr.warning(mensagem); }
        else { toastr.success(mensagem); }
    }

    function pedir(url, corpo) {
        return fetch(url, {
            method: 'POST',
            headers: {
                // Os dois: o Accept e o que conta, o X-Requested-With fica
                // por habito e porque ha codigo antigo que olha para ele.
                'Accept': 'application/json',
                'X-Requested-With': 'XMLHttpRequest'
            },
            body: corpo,
            credentials: 'same-origin'
        }).then(function (r) {
            // Uma sessao que expirou responde com o HTML do login. Nesse caso
            // mais vale ir la ter do que falhar em silencio.
            if (r.status === 401 || r.redirected) {
                window.location.href = '/Identity/Account/Login?returnUrl=' +
                    encodeURIComponent(window.location.pathname + window.location.search);
                return null;
            }

            if (!r.ok) { throw new Error('HTTP ' + r.status); }

            return r.json();
        });
    }

    // ---------------------------------------------------------------- carrinho

    function actualizarContagem(n) {
        var badge = document.querySelector('.small-cart-count');
        if (!badge) { return; }

        badge.textContent = n;
        badge.hidden = (n === 0);

        if (n > 0) {
            badge.classList.remove('bump');
            // Forca o browser a recomecar a animacao quando se carrega duas
            // vezes seguidas.
            void badge.offsetWidth;
            badge.classList.add('bump');
        }
    }

    // O subtotal e o total sao numeros diferentes desde que ha codigos de
    // desconto: antes isto escrevia o mesmo valor nos dois sitios.
    function actualizarDesconto(dados) {
        var subtotal = document.querySelector('[data-cart-subtotal]');
        if (subtotal && dados.subtotal) { subtotal.textContent = dados.subtotal; }

        var linha = document.querySelector('[data-discount-line]');
        var forma = document.querySelector('.desconto-forma');
        var activo = document.querySelector('.desconto-activo');
        var tem = !!dados.codigo;

        if (linha) { linha.hidden = !tem; }
        if (forma) { forma.hidden = tem; }
        if (activo) { activo.hidden = !tem; }

        if (!tem) { return; }

        var valor = document.querySelector('[data-discount-amount]');
        if (valor) { valor.textContent = '\u2212 ' + dados.desconto; }

        var codigo = document.querySelector('[data-discount-code]');
        if (codigo) { codigo.textContent = dados.codigo; }

        var percentagem = document.querySelector('[data-discount-percent]');
        if (percentagem) { percentagem.textContent = dados.percentagem; }
    }

    function actualizarPaginaDoCarrinho(dados) {
        var totalGeral = document.querySelector('[data-cart-total]');
        if (totalGeral) { totalGeral.textContent = dados.total; }

        actualizarDesconto(dados);

        // Uma resposta sem produto podia ser o Clear ou podia ser um codigo
        // de desconto, que mexe no total e deixa as linhas como estao. Sem o
        // dados.vazio, aplicar um desconto apagava o carrinho do ecra.
        if (dados.produtoId == null) {
            if (dados.vazio) {
                document.querySelectorAll('[data-cart-line]').forEach(function (linha) {
                    linha.remove();
                });
            }
        } else {
            var linha = document.querySelector('[data-cart-line="' + dados.produtoId + '"]');

            if (linha && dados.removida) {
                linha.classList.add('a-sair');
                setTimeout(function () { linha.remove(); mostrarVazioSePreciso(dados); }, 260);
                return;
            }

            if (linha) {
                var caixa = linha.querySelector('input[name="quantity"]');
                if (caixa) {
                    caixa.value = dados.quantidade;
                    caixa.max = dados.stock;
                }

                var mais = linha.querySelector('[data-cart-more]');
                if (mais) { mais.disabled = (dados.quantidade >= dados.stock); }

                var totalLinha = linha.querySelector('[data-line-total]');
                if (totalLinha) { totalLinha.textContent = dados.linhaTotal; }
            }
        }

        mostrarVazioSePreciso(dados);
    }

    function mostrarVazioSePreciso(dados) {
        if (!dados.vazio) { return; }

        var tabela = document.querySelector('[data-cart-table]');
        var vazio = document.querySelector('[data-cart-empty]');

        if (tabela) { tabela.hidden = true; }
        if (vazio) { vazio.hidden = false; }
    }

    function tratarCarrinho(form, botao) {
        var dados = new FormData(form);

        // Um botao com formaction manda para outra accao (o - e o + da
        // quantidade partilham o formulario com a caixa de texto).
        var url = (botao && botao.getAttribute('formaction')) || form.action;

        form.classList.add('a-enviar');

        pedir(url, dados)
            .then(function (dados) {
                if (!dados) { return; }

                actualizarContagem(dados.contagem);
                aviso(dados.tipo, dados.mensagem);

                if (document.querySelector('[data-cart-table]')) {
                    actualizarPaginaDoCarrinho(dados);
                }
            })
            .catch(function () {
                // Se o pedido falhou, o formulario normal ainda funciona.
                form.submit();
            })
            .finally(function () {
                form.classList.remove('a-enviar');
            });
    }

    // --------------------------------------------------------------- favoritos

    function tratarFavorito(form) {
        form.classList.add('a-enviar');

        pedir(form.action, new FormData(form))
            .then(function (dados) {
                if (!dados) { return; }

                aviso(dados.tipo, dados.mensagem);

                var icone = form.querySelector('[data-fav-icon]');
                if (icone) {
                    icone.src = icone.getAttribute(dados.favorito ? 'data-cheio' : 'data-vazio');
                    icone.classList.remove('bump');
                    void icone.offsetWidth;
                    icone.classList.add('bump');
                }

                var texto = form.querySelector('[data-fav-text]');
                if (texto) {
                    texto.textContent = dados.favorito ? 'Nos favoritos' : 'Adicionar aos favoritos';
                }

                form.setAttribute('data-favorito', dados.favorito ? 'sim' : 'nao');

                var contador = document.querySelector('[data-fav-count]');
                if (contador) {
                    contador.textContent = dados.total;
                    contador.hidden = (dados.total === 0);
                }

                // Na propria pagina dos favoritos, tirar e fazer desaparecer.
                var cartao = form.closest('[data-fav-card]');
                if (cartao && !dados.favorito) {
                    cartao.classList.add('a-sair');
                    setTimeout(function () { cartao.remove(); }, 260);
                }
            })
            .catch(function () { form.submit(); })
            .finally(function () { form.classList.remove('a-enviar'); });
    }

    // ------------------------------------------------------------------ ligacao

    document.addEventListener('submit', function (e) {
        var form = e.target;
        var tipo = form.getAttribute('data-ajax');

        if (!tipo) { return; }

        e.preventDefault();

        if (tipo === 'cart') {
            tratarCarrinho(form, e.submitter);
        } else if (tipo === 'fav') {
            tratarFavorito(form);
        }
    });

    // A caixa da quantidade envia sozinha quando muda, por isso o botao
    // "Actualizar" so e preciso sem JavaScript.
    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('.js-qty-submit').forEach(function (b) { b.hidden = true; });

        document.querySelectorAll('[data-cart-line] input[name="quantity"]').forEach(function (caixa) {
            caixa.addEventListener('change', function () {
                caixa.form.requestSubmit
                    ? caixa.form.requestSubmit()
                    : caixa.form.dispatchEvent(new Event('submit', { cancelable: true, bubbles: true }));
            });
        });
    });
})();
