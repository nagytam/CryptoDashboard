Feature: Navigation
  Every page of the site can be reached from the main menu or opened directly.

  Scenario Outline: The main menu opens each page
    Given I open the dashboard
    When I click "<menu item>" in the main menu
    Then I see the page heading "<heading>"

    Examples:
      | menu item   | heading            |
      | Market cap  | Market capitalization |
      | Stock market | Stock market |
      | Economy | Economy |
      | Simulator   | Trade simulator    |
      | Forecast    | Price forecast     |
      | History     | Price history      |
      | AI model    | AI model           |
      | Settings    | Settings           |
      | Disclaimer  | Disclaimer         |
      | Prices      | Crypto prices      |
      | Commodities | Commodities        |
      | Bitcoin network | Bitcoin network |
      | Block explorer | Block explorer |
      | Crypto tax  | Crypto tax         |
      | Correlation matrix | Correlation matrix |
      | Risk statistics | Risk statistics |
      | Bitcoin rainbow chart | Bitcoin rainbow chart |
      | Liquidations | Liquidations |
      | Paper money | Paper money |
      | Risk-free rate | Risk-free rate |
      | Mining pools and difficulty | Mining pools and difficulty |
      | Spot Bitcoin ETF flows | Spot Bitcoin ETF flows |
      | Bitcoin treasury companies | Bitcoin treasury companies |
      | Quantum readiness of the coins | Quantum readiness of the coins |

  Scenario Outline: A page opens directly at its address
    Given I open the page "<route>"
    Then I see the page heading "<heading>"

    Examples:
      | route          | heading            |
      | market-cap     | Market capitalization |
      | stocks         | Stock market |
      | economy        | Economy |
      | simulator      | Trade simulator    |
      | forecast       | Price forecast     |
      | history        | Price history      |
      | coin/BTCUSDT   | Bitcoin            |
      | ai-model       | AI model           |
      | settings       | Settings           |
      | disclaimer     | Disclaimer         |
      | alerts         | Price alerts       |
      | exchange-spread | Exchange price spread |
      | real-returns   | Returns after inflation |
      | crypto-markets | Crypto and stock markets |
      | halving        | Bitcoin halving    |
      | staking        | Staking yields and Treasury yields |
      | commodities    | Commodities        |
      | bitcoin-network | Bitcoin network   |
      | block-explorer | Block explorer     |
      | crypto-tax     | Crypto tax         |
      | hash-price    | Hash price and miner profitability |
      | options        | Options            |
      | solana         | Solana network     |
      | chain-tvl      | Value locked by chain |
      | spot-bitcoin-etfs | Spot Bitcoin ETFs |
      | etf-flows | Spot Bitcoin ETF flows |
      | mining | Mining pools and difficulty |
      | risk-free-rates | Risk-free rate |
      | bitcoin-treasuries | Bitcoin treasury companies |
      | quantum-readiness | Quantum readiness of the coins |

  Scenario: An unknown address explains that the page was not found
    Given I open the page "no-such-page"
    Then I see the page heading "Page not found"
    When I click the link "Back to the prices"
    Then I see the page heading "Crypto prices"
