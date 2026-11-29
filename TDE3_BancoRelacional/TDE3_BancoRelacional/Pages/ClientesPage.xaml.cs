using System.Net.Mail;
using TDE3_BancoRelacional.Data;
using TDE3_BancoRelacional.Models;

namespace TDE3_BancoRelacional.Pages
{
    public partial class ClientesPage : ContentPage
    {
        private readonly DatabaseService _db;
        private Cliente? _selecionado;

        public ClientesPage(DatabaseService db)
        {
            InitializeComponent();
            _db = db;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CarregarAsync();
        }

        private async Task CarregarAsync() => Lista.ItemsSource = await _db.GetClientesAsync();

        private static string? Validar(string nome, string email, string telefone)
        {
            if (nome.Length < 3) return "O nome deve ter pelo menos 3 caracteres.";
            if (nome.Length > 100) return "O nome pode ter no máximo 100 caracteres.";
            if (string.IsNullOrWhiteSpace(email)) return "Informe o e-mail.";
            try { _ = new MailAddress(email); }
            catch { return "E-mail inválido."; }
            if (telefone.Length is < 10 or > 11) return "O telefone deve ter 10 ou 11 dígitos (com DDD).";
            return null;
        }

        private async void OnSalvarClicked(object? sender, EventArgs e)
        {
            var nome = NomeEntry.Text?.Trim() ?? "";
            var email = EmailEntry.Text?.Trim() ?? "";
            var tel = new string((TelefoneEntry.Text ?? "").Where(char.IsDigit).ToArray());

            var erro = Validar(nome, email, tel);
            if (erro != null)
            {
                await DisplayAlertAsync("Validação", erro, "OK");
                return;
            }

            if (await _db.EmailExisteAsync(email, _selecionado?.Id ?? 0))
            {
                await DisplayAlertAsync("Validação", "Já existe um cliente com este e-mail.", "OK");
                return;
            }

            var cliente = _selecionado ?? new Cliente();
            cliente.Nome = nome;
            cliente.Email = email;
            cliente.Telefone = tel;

            await _db.SalvarClienteAsync(cliente);
            Limpar();
            await CarregarAsync();
        }

        private async void OnExcluirClicked(object? sender, EventArgs e)
        {
            if (_selecionado == null)
            {
                await DisplayAlertAsync("Atenção", "Selecione um cliente na lista.", "OK");
                return;
            }

            if (await _db.ClienteTemComprasAsync(_selecionado.Id))
            {
                await DisplayAlertAsync("Não permitido", "Este cliente possui compras cadastradas.", "OK");
                return;
            }

            if (!await DisplayAlertAsync("Confirmar", $"Excluir {_selecionado.Nome}?", "Sim", "Não")) return;

            await _db.ExcluirClienteAsync(_selecionado);
            Limpar();
            await CarregarAsync();
        }

        private void OnLimparClicked(object? sender, EventArgs e) => Limpar();

        private void OnSelecionado(object? sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not Cliente c) return;
            _selecionado = c;
            NomeEntry.Text = c.Nome;
            EmailEntry.Text = c.Email;
            TelefoneEntry.Text = c.Telefone;
            SalvarBtn.Text = "Atualizar";
        }

        private void Limpar()
        {
            _selecionado = null;
            Lista.SelectedItem = null;
            NomeEntry.Text = EmailEntry.Text = TelefoneEntry.Text = "";
            SalvarBtn.Text = "Salvar";
        }
    }
}