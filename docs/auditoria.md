# Log de auditoria: pendências

Situação: **adiado**. Fazer junto com a autenticação e os perfis (veja [permissoes.md](permissoes.md)). Antes dela, a pessoa só escolhe o nome em uma lista, e o registro não prova quem fez.

O log de auditoria diz quem mudou, o quê, o valor antes e depois, e quando. Não é o log técnico, que serve para investigar erros e já existe.

## Já registra a pessoa

Com o nome escolhido na entrada, sem garantia:

- Venda, sangria, suprimento, abertura e fechamento de caixa.
- Ajuste e transferência de estoque.
- Entrada de mercadoria: o histórico da nota guarda quem lançou, alterou, mandou conferir, finalizou a contagem, pediu nova contagem, resolveu diferença, concluiu, cancelou e estornou, com data e hora. Cada leitura da contagem guarda quem a fez.
- Devolução, com a aprovação registrada no estoque e no caixa.
- Bloqueio de produto em vigor.

## Não registra, em ordem de importância

1. **Preços:** preço de venda, preço de caixa ou fardo e markup. O histórico guarda valor e data, mas não a pessoa.
2. **Logins, perfis e acesso por loja:** criar, desativar, trocar senha e mudar perfil.
3. **Configurações:** opções gerais e de cada loja, como pedir e contar o dinheiro do caixa e conferir a mercadoria.
4. **Produtos:** cadastro, alteração, exclusão, categoria, caixas e múltiplos.
5. **Desbloqueio de produto:** o bloqueio é apagado ao liberar, e some quem bloqueou e quem liberou.
6. **Integrações:** trocar chave ou segredo, desligar canal, e aprovar, descartar, conferir ou processar de novo um pedido.
7. **Cancelamentos:** venda cancelada antes do pagamento, devolução e transferência canceladas. Guardam a data, mas não a pessoa.
8. **Cadastros:** lojas, dados fiscais, fornecedores e categorias.

## Entrada de mercadoria

Já registra a pessoa em cada passo (veja acima). O nome é o escolhido na entrada, sem senha: não prova quem fez. Com o login, a pessoa passa a vir dele.

## Regras para quando for feito

1. A pessoa vem do login, nunca do `userId` enviado na chamada.
2. Registrar também as tentativas de entrar que falharam e as ações recusadas por falta de permissão.
3. Gravar na mesma transação da mudança: se uma falhar, a outra não fica.
4. Ninguém altera nem apaga o registro pelo sistema.
5. Guardar data e hora, pessoa, loja, serviço (Gerencial, PDV, Conferência ou Integrações), ação, item, e valor antes e depois.
6. Nunca guardar senha, chave, segredo nem dados pessoais do comprador.
7. Mudança feita por um canal das Integrações fica em nome do canal, não de uma pessoa.
8. Ter tela de consulta no Gerencial, com filtro por pessoa, período e tipo, só para quem tiver permissão.

## Falta decidir

- Por quanto tempo guardar.
- Se consultas também são registradas, como ver custo e lucro, ou só as mudanças.
