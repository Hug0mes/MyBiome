// A janela de conversa da loja.
//
// Nao ha inteligencia nenhuma deste lado nem do outro: o servidor reconhece
// um punhado de perguntas e responde com o que esta na base de dados. Por
// isso a caixa abre com botoes — e mais honesto oferecer o que se sabe
// responder do que uma caixa vazia que promete tudo.
(function () {
	'use strict';

	var caixa = document.getElementById('mbAssistente');
	if (!caixa) { return; }

	var abrir = document.getElementById('mbAssistenteAbrir');
	var fechar = document.getElementById('mbAssistenteFechar');
	var painel = document.getElementById('mbAssistentePainel');
	var conversa = document.getElementById('mbAssistenteConversa');
	var forma = document.getElementById('mbAssistenteForma');
	var texto = document.getElementById('mbAssistenteTexto');

	var endereco = caixa.getAttribute('data-url');
	var jaAbriu = false;
	var aEsperar = false;

	function escrever(quem, conteudo) {
		var linha = document.createElement('div');
		linha.className = 'mb-assistente-linha mb-assistente-' + quem;

		// textContent e nao innerHTML: o que vem da base de dados (nomes de
		// plantas, estados de encomenda) entra como texto e nunca como HTML.
		conteudo.split('\n').forEach(function (paragrafo) {
			var p = document.createElement('p');
			p.textContent = paragrafo;
			linha.appendChild(p);
		});

		conversa.appendChild(linha);
		conversa.scrollTop = conversa.scrollHeight;
		return linha;
	}

	function oferecer(resposta) {
		// Os botoes da resposta anterior saem. Deixados la, a caixa enche-se
		// de filas iguais e deixa de se perceber quais sao os de agora.
		conversa.querySelectorAll('.mb-assistente-sugestoes').forEach(function (velhos) {
			velhos.remove();
		});

		var linha = escrever('dele', resposta.texto);

		if (resposta.ligacao) {
			var ligacao = document.createElement('a');
			ligacao.className = 'mb-assistente-ligacao';
			ligacao.href = resposta.ligacao;
			ligacao.textContent = resposta.textoDaLigacao || resposta.ligacao;
			linha.appendChild(ligacao);
		}

		if (resposta.sugestoes && resposta.sugestoes.length) {
			var caixaDeBotoes = document.createElement('div');
			caixaDeBotoes.className = 'mb-assistente-sugestoes';

			resposta.sugestoes.forEach(function (sugestao) {
				var botao = document.createElement('button');
				botao.type = 'button';
				botao.textContent = sugestao.texto;
				botao.addEventListener('click', function () {
					escrever('meu', sugestao.texto);
					perguntar(sugestao.envio);
				});
				caixaDeBotoes.appendChild(botao);
			});

			linha.appendChild(caixaDeBotoes);
		}

		conversa.scrollTop = conversa.scrollHeight;
	}

	function perguntar(pergunta) {
		if (aEsperar) { return; }
		aEsperar = true;

		var dados = new FormData(forma);
		dados.set('texto', pergunta || '');

		fetch(endereco, { method: 'POST', body: dados, credentials: 'same-origin' })
			.then(function (r) {
				if (!r.ok) { throw new Error(r.status); }
				return r.json();
			})
			.then(oferecer)
			.catch(function () {
				// Nao se finge que correu bem. Tambem nao se mostra o erro
				// tecnico a quem so queria saber da encomenda.
				escrever('dele', caixa.getAttribute('data-erro') ||
					'I could not reach the shop just now. Try again in a moment.');
			})
			.then(function () { aEsperar = false; });
	}

	abrir.addEventListener('click', function () {
		var aberto = !painel.hidden;
		painel.hidden = aberto;
		abrir.setAttribute('aria-expanded', String(!aberto));

		if (!aberto && !jaAbriu) {
			jaAbriu = true;
			perguntar('');          // a saudacao e os botoes iniciais
		}

		if (!aberto) { texto.focus(); }
	});

	fechar.addEventListener('click', function () {
		painel.hidden = true;
		abrir.setAttribute('aria-expanded', 'false');
		abrir.focus();
	});

	document.addEventListener('keydown', function (e) {
		if (e.key === 'Escape' && !painel.hidden) {
			painel.hidden = true;
			abrir.setAttribute('aria-expanded', 'false');
			abrir.focus();
		}
	});

	forma.addEventListener('submit', function (e) {
		e.preventDefault();

		var pergunta = texto.value.trim();
		if (!pergunta) { return; }

		escrever('meu', pergunta);
		texto.value = '';
		perguntar(pergunta);
	});
})();
