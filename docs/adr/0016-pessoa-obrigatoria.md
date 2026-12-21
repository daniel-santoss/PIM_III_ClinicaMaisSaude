# 0016. Login, paciente e profissional sempre têm Pessoa

- **Data:** 21/12/2026
- **Situação:** Aceito

## Contexto
A identidade (nome, CPF, e-mail) vive só em `Pessoas`, mas a coluna `PessoaId` ainda aceitava nulo em
`LoginPortal`, `Pacientes` e `Profissionais`, sobra da migração em etapas. Nenhum fluxo cria registro sem
Pessoa, e o banco local não tinha nenhum. Mesmo assim, o nulo se espalhava: o contrato declarava nome, CPF
e e-mail como `string | null`, e o web e o mobile tratavam um caso que não existe.

Além disso, paciente e profissional chegam à Pessoa por dois caminhos (direto e pelo login), e só o
cuidado de quem escrevia o código impedia que divergissem.

## Opções
1. Deixar como está e continuar tratando os nulos.
2. Tornar `PessoaId` obrigatório e fazer o perfil herdar a Pessoa do login.
3. Eliminar um dos dois caminhos (padrão *Party*, a versão completa do E1-08).

## Decisão
Opção 2. A opção 3 mexe em cerca de 70 pontos (token, checagem de dono, notificações) e continua no backlog.
- **Banco:** `PessoaId` é `NOT NULL` nas três tabelas (migration `Fase27_PessoaObrigatoria`). Se houver
  registro sem Pessoa, a migration para e avisa, em vez de gravar o GUID zerado que o EF sugere.
- **Domínio:** `Paciente` e `Profissional` são criados a partir do login (`new Paciente(usuario)`) e copiam
  o `PessoaId` dele. `AtivarComConta` recusa a conta de outra pessoa.
- **Contrato:** 19 campos deixaram de ser anuláveis, e os fronts perderam os tratamentos que sobraram.

## Consequências
- O telefone continua anulável, porque é opcional de verdade.
- Quem lê `x.Pessoa.Nome` precisa ter carregado a Pessoa (`Include`). Esquecer agora dá erro, em vez de
  mostrar o nome em branco.
- O banco ainda não garante que os dois caminhos levem à mesma Pessoa; quem garante é o domínio.
- **Volta:** a migration tem `Down`, testado numa cópia do banco local.
